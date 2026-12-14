using System.IO.Compression;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Xml.Linq;
using BillingRequest.Application;
using BillingRequest.Contracts;
using BillingRequest.Domain;
using BillingRequest.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
namespace BillingRequest.Tests;

public sealed class OperationsTests
{
    [Fact]
    public void LegacySnapshotWithLostFeePercentagesRequiresReconciliation()
    {
        var input = DomainTests.Input();
        input.Lines[0].MergeGroup = 1;
        var invoice = new Invoice { CalculationVersion = "Legacy-stored-v1", Data = input, Totals = InvoicePolicy.Calculate(input) };
        var error = Assert.Throws<BusinessException>(() => NavisionExportPolicy.Rows(invoice, 1));
        Assert.Contains("eredeti adminisztrációs díjak", error.Message);
        invoice.CalculationVersion = "Legacy-stored-v2";
        Assert.Equal(2, NavisionExportPolicy.Rows(invoice, 1).Count);
    }

    [Theory]
    [InlineData("", "2026. január - 2026. február", "Adminisztrációs díj")]
    [InlineData("ENG", "January, 2026 - February, 2026", "Administration cost")]
    public void PeriodicForeignCurrencyFeesUseInvoicePrecisionAndLanguage(string language, string period, string feeText)
    {
        var input = DomainTests.Input();
        input.Currency = input.AgreementCurrency = "EUR";
        input.LanguageCode = language;
        input.PeriodicSettlement = true;
        input.PeriodStart = new(2026, 1, 1);
        input.PeriodEnd = new(2026, 2, 28);
        input.Lines[0].MergeGroup = 1;
        input.Lines[0].Quantity = 1;
        input.Lines[0].UnitPrice = 2.50m;
        input.FixedAdminCosts = [new() { JobNumber = input.Lines[0].JobNumber, NetAmount = 1.235m }];
        var invoice = new Invoice { Data = input, Totals = InvoicePolicy.Calculate(input) };
        var rows = NavisionExportPolicy.Rows(invoice, 400);
        Assert.Equal(2, rows.Count);
        Assert.Equal(period, rows[1][11]);
        Assert.Equal(feeText, rows[1][38]);
        Assert.Equal("1,36", rows[1][43]);
    }

    [Theory]
    [InlineData("csv")]
    [InlineData("xlsx")]
    public async Task LegacyMergeGroupsKeepTheirRowsAndAppendFeesByJobAndBudget(string format)
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var input = DomainTests.Input();
        input.CustomerDimension = "CUSTOMER";
        input.AdminMergeGroup = 1;
        input.Lines =
        [
            new() { MergeGroup = 1, JobNumber = "A", BudgetCode = "X", Description = "Első", ResourceCode = 4, UnitPrice = 100 },
            new() { MergeGroup = 1, JobNumber = "B", BudgetCode = "X", Description = "Második", ResourceCode = 7, UnitPrice = 150, AdminPercent = 5 },
            new() { MergeGroup = 2, JobNumber = "B", BudgetCode = "Y", Description = "Harmadik", ResourceCode = 8, UnitPrice = 100, AdminPercent = 5 }
        ];
        input.FixedAdminCosts =
        [
            new() { JobNumber = "B", BudgetCode = "X", NetAmount = 2.5m },
            new() { JobNumber = "B", BudgetCode = "Y", NetAmount = -5 },
            new() { JobNumber = "A", BudgetCode = "X", NetAmount = 3 },
            new() { JobNumber = "A", BudgetCode = "Z", NetAmount = 0 }
        ];
        var created = await client.PostAsJsonAsync("/api/invoices", input);
        created.EnsureSuccessStatusCode();
        var invoice = (await created.Content.ReadFromJsonAsync<InvoiceDto>())!;
        invoice = await Advance(client, await Advance(client, invoice, RequestStatus.Approved), RequestStatus.Submitted);
        var response = await client.PostAsJsonAsync("/api/exports", new ExportRequest([new(invoice.Id, invoice.Version)], format));
        response.EnsureSuccessStatusCode();
        var batch = (await response.Content.ReadFromJsonAsync<ExportBatchDto>())!;
        var bytes = await client.GetByteArrayAsync($"/api/exports/{batch.Id}");
        string[][] rows;
        if (format == "csv")
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            Assert.True(bytes.AsSpan().IndexOf(new byte[] { 0x45, 0x6c, 0x73, 0x8b }) >= 0);
            rows = Encoding.GetEncoding(852).GetString(bytes).Split("\r\n", StringSplitOptions.RemoveEmptyEntries)
                .Select(line => line.Split(';')).ToArray();
        }
        else
        {
            using var zip = new ZipArchive(new MemoryStream(bytes));
            using var sheet = zip.GetEntry("xl/worksheets/sheet1.xml")!.Open();
            XNamespace ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
            rows = XDocument.Load(sheet).Descendants(ns + "row")
                .Select(row => row.Elements(ns + "c").Select(cell => cell.Value).ToArray()).ToArray();
        }
        Assert.All(rows, row => Assert.Equal(62, row.Length));
        Assert.Equal(["Első", "Második", "Harmadik", "Adminisztrációs díj", "Adminisztrációs díj", "Adminisztrációs díj"], rows.Select(row => row[38]));
        Assert.Equal(["04", "07", "08", "17", "17", "17"], rows.Select(row => row[37]));
        Assert.Equal(["100", "150", "100", "10", "0", "3"], rows.Select(row => row[43]));
        Assert.Equal(["A", "B", "B", "B", "B", "A"], rows.Select(row => row[48]));
        Assert.Equal(["X", "X", "Y", "X", "Y", "X"], rows.Select(row => row[51]));
    }

    [Fact] public async Task MultipleCompanyExportCreatesSeparateFilesWithOneCommit()
    {
        using var factory = new ApiFactory(); using var client = factory.CreateClient();
        var first = await Advance(client, await Advance(client, await Create(client, "Multi PS"), RequestStatus.Approved), RequestStatus.Submitted);
        var input = DomainTests.Input("Multi AAPS"); input.Company = "HU_AAPS"; input.CustomerDimension = "AAPS-DIM"; input.Lines[0].ResourceCode = 321;
        input.RecipientEmail = "other@example.invalid"; // Same customer code in another company may have different dispatch data.
        var second = (await (await client.PostAsJsonAsync("/api/invoices", input)).Content.ReadFromJsonAsync<InvoiceDto>())!;
        second = await Advance(client, await Advance(client, second, RequestStatus.Approved), RequestStatus.Submitted);
        var response = await client.PostAsJsonAsync("/api/exports/multiple", new ExportRequest([new(first.Id, first.Version), new(second.Id, second.Version)]));
        response.EnsureSuccessStatusCode();
        var batches = (await response.Content.ReadFromJsonAsync<List<ExportBatchDto>>())!;
        Assert.Equal(2, batches.Count); Assert.All(batches, x => Assert.Equal(1, x.InvoiceCount));
        Assert.Single(batches, x => x.FileName.StartsWith("HU_PS_BR_NORMAL_")); Assert.Single(batches, x => x.FileName.StartsWith("HU_AAPS_BR_NORMAL_"));
        Assert.Equal(RequestStatus.Exported, (await client.GetFromJsonAsync<InvoiceDto>($"/api/invoices/{first.Id}"))!.Status);
        Assert.Equal(RequestStatus.Exported, (await client.GetFromJsonAsync<InvoiceDto>($"/api/invoices/{second.Id}"))!.Status);
    }

    [Fact] public async Task LaterCompanyExportFailureRollsBackEarlierFilesAndStates()
    {
        using var factory = new ApiFactory(); using var client = factory.CreateClient();
        async Task<InvoiceDto> Submitted(string company, bool invalidCsv)
        {
            var input = DomainTests.Input("Rollback " + company); input.Company = company; input.CustomerDimension = "DEMO"; input.Lines[0].ResourceCode = 123;
            if (invalidCsv) input.Lines[0].Description = "Invalid; CSV description";
            var invoice = (await (await client.PostAsJsonAsync("/api/invoices", input)).Content.ReadFromJsonAsync<InvoiceDto>())!;
            return await Advance(client, await Advance(client, invoice, RequestStatus.Approved), RequestStatus.Submitted);
        }
        var first = await Submitted("HU_AAPS", false); var later = await Submitted("HU_TSPS", true);
        var response = await client.PostAsJsonAsync("/api/exports/multiple", new ExportRequest([new(first.Id, first.Version), new(later.Id, later.Version)], "csv"));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty((await client.GetFromJsonAsync<List<ExportBatchDto>>("/api/exports"))!);
        foreach (var original in new[] { first, later })
        {
            var current = (await client.GetFromJsonAsync<InvoiceDto>($"/api/invoices/{original.Id}"))!;
            Assert.Equal(RequestStatus.Submitted, current.Status); Assert.Equal(original.Version, current.Version);
            Assert.DoesNotContain(current.History, x => x.Action == "Exported"); Assert.Empty(current.ExternalId);
        }
    }
    [Fact] public async Task ReExportCanResetEntireBatchWithoutCreatingAnotherFile()
    {
        using var factory = new ApiFactory(); using var client = factory.CreateClient();
        var invoice = await Advance(client, await Advance(client, await Create(client, "Reset whole export"), RequestStatus.Approved), RequestStatus.Submitted);
        var batch = (await (await client.PostAsJsonAsync("/api/exports", new ExportRequest([new(invoice.Id, invoice.Version)]))).Content.ReadFromJsonAsync<ExportBatchDto>())!;
        var row = Assert.Single((await client.GetFromJsonAsync<List<ReExportRow>>($"/api/exports/{batch.Id}/invoices"))!);
        var response = await client.PostAsJsonAsync("/api/exports/re-export", new ReExportRequest(batch.Id, [new(row.Id, row.Version, false, "Correct all forms")], "xlsx"));
        response.EnsureSuccessStatusCode();
        Assert.True(response.StatusCode == HttpStatusCode.NoContent || await response.Content.ReadAsStringAsync() == "null");
        Assert.Equal(RequestStatus.Created, (await client.GetFromJsonAsync<InvoiceDto>($"/api/invoices/{invoice.Id}"))!.Status);
        Assert.Single((await client.GetFromJsonAsync<List<ExportBatchDto>>("/api/exports"))!);
    }
    [Fact] public async Task ReExportKeepsOriginalArtifactAndAuditsResetAndResendAtomically()
    {
        using var factory = new ApiFactory(); using var client = factory.CreateClient();
        var first = await Advance(client, await Advance(client, await Create(client, "Re-export first"), RequestStatus.Approved), RequestStatus.Submitted);
        var second = await Advance(client, await Advance(client, await Create(client, "Re-export second"), RequestStatus.Approved), RequestStatus.Submitted);
        var batch = (await (await client.PostAsJsonAsync("/api/exports", new ExportRequest([new(first.Id, first.Version), new(second.Id, second.Version)]))).Content.ReadFromJsonAsync<ExportBatchDto>())!;
        var original = await client.GetByteArrayAsync($"/api/exports/{batch.Id}");
        var rows = (await client.GetFromJsonAsync<List<ReExportRow>>($"/api/exports/{batch.Id}/invoices"))!;
        var invalid = new ReExportRequest(batch.Id, rows.Select(x => new ReExportSelection(x.Id, x.Version, x.Id == first.Id, x.Id == first.Id ? "Retry import" : "")).ToArray(), "xlsx");
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/exports/re-export", invalid)).StatusCode);
        Assert.Equal(RequestStatus.Exported, (await client.GetFromJsonAsync<InvoiceDto>($"/api/invoices/{first.Id}"))!.Status);
        var request = invalid with { Invoices = rows.Select(x => new ReExportSelection(x.Id, x.Version, x.Id == first.Id, "Correct previous import")).ToArray() };
        var response = await client.PostAsJsonAsync("/api/exports/re-export", request); response.EnsureSuccessStatusCode();
        var reexport = (await response.Content.ReadFromJsonAsync<ExportBatchDto>())!;
        Assert.NotEqual(batch.Id, reexport.Id); Assert.Equal(original, await client.GetByteArrayAsync($"/api/exports/{batch.Id}"));
        var reset = (await client.GetFromJsonAsync<InvoiceDto>($"/api/invoices/{second.Id}"))!;
        Assert.Equal(RequestStatus.Created, reset.Status); Assert.Equal("ExportReverted", reset.History.Last().Action);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync("/api/exports/re-export", request)).StatusCode);
    }
    private static async Task<InvoiceDto> Create(HttpClient client, string name = "Operations")
    {
        var input = DomainTests.Input(name); input.CustomerDimension = "DIM-TEST"; input.RecipientEmail = "test@example.invalid"; input.Lines[0].ResourceCode = 123;
        var result = await client.PostAsJsonAsync("/api/invoices", input); result.EnsureSuccessStatusCode();
        return (await result.Content.ReadFromJsonAsync<InvoiceDto>())!;
    }
    private static async Task<InvoiceDto> Advance(HttpClient client, InvoiceDto invoice, RequestStatus target)
    {
        var result = await client.PostAsJsonAsync($"/api/invoices/{invoice.Id}/status", new TransitionRequest(target, invoice.Version)); result.EnsureSuccessStatusCode();
        return (await result.Content.ReadFromJsonAsync<InvoiceDto>())!;
    }
    [Fact] public async Task AttachmentRoundTripUpdatesAuditAndVersion()
    {
        using var factory = new ApiFactory(); using var client = factory.CreateClient(); var invoice = await Create(client);
        var bytes = Encoding.UTF8.GetBytes("Teszt csatolmány");
        var upload = await client.PostAsync($"/api/invoices/{invoice.Id}/attachments?version=1&name=test.txt", new ByteArrayContent(bytes));
        upload.EnsureSuccessStatusCode(); var attachment = (await upload.Content.ReadFromJsonAsync<AttachmentDto>())!;
        Assert.Equal(bytes.Length, attachment.Length); Assert.Equal(bytes, await client.GetByteArrayAsync($"/api/attachments/{attachment.Id}"));
        var reloaded = (await client.GetFromJsonAsync<InvoiceDto>($"/api/invoices/{invoice.Id}"))!; Assert.Equal(2, reloaded.Version); Assert.Equal("AttachmentAdded", reloaded.History.Last().Action);
        Assert.Equal(HttpStatusCode.Conflict, (await client.DeleteAsync($"/api/attachments/{attachment.Id}?version=1")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"/api/attachments/{attachment.Id}?version=2")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/attachments/{attachment.Id}")).StatusCode);
    }
    [Theory] [InlineData("../secret.txt")] [InlineData("file.exe")] [InlineData("C:%5Cfile.txt")]
    public async Task RejectsUnsafeAttachmentNames(string name)
    {
        using var factory = new ApiFactory(); using var client = factory.CreateClient(); var invoice = await Create(client);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsync($"/api/invoices/{invoice.Id}/attachments?version=1&name={name}", new ByteArrayContent([1]))).StatusCode);
    }
    [Fact] public async Task ExportAndLedgerMatchAreTransactionalAndIdempotent()
    {
        using var factory = new ApiFactory(); using var client = factory.CreateClient(); var invoice = await Create(client);
        invoice = await Advance(client, invoice, RequestStatus.Approved); invoice = await Advance(client, invoice, RequestStatus.Submitted);
        var exportResponse = await client.PostAsJsonAsync("/api/exports", new ExportRequest([new(invoice.Id, invoice.Version)])); exportResponse.EnsureSuccessStatusCode();
        var batch = (await exportResponse.Content.ReadFromJsonAsync<ExportBatchDto>())!;
        var content = await client.GetByteArrayAsync($"/api/exports/{batch.Id}");
        using var zip = new ZipArchive(new MemoryStream(content));
        using var sheet = zip.GetEntry("xl/worksheets/sheet1.xml")!.Open(); var doc = XDocument.Load(sheet);
        XNamespace ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        Assert.Equal(62, doc.Descendants(ns + "row").First().Elements(ns + "c").Count());
        invoice = (await client.GetFromJsonAsync<InvoiceDto>($"/api/invoices/{invoice.Id}"))!;
        Assert.Equal(RequestStatus.Exported, invoice.Status); Assert.Equal($"{invoice.Number}_BILLREQ", invoice.ExternalId);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync("/api/exports", new ExportRequest([new(invoice.Id, invoice.Version)]))).StatusCode);
        var ledger = new[] { new LedgerMatch(invoice.Id, invoice.ExternalId, "BC-TEST-001", invoice.Version) };
        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsJsonAsync("/api/ledger/import", ledger)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsJsonAsync("/api/ledger/import", ledger)).StatusCode);
        invoice = (await client.GetFromJsonAsync<InvoiceDto>($"/api/invoices/{invoice.Id}"))!;
        Assert.Equal(RequestStatus.Completed, invoice.Status); Assert.Equal("BC-TEST-001", invoice.DocumentNumber);
        var mail = await client.PostAsJsonAsync("/api/dispatch", new DispatchRequest(invoice.Id, invoice.Version)); mail.EnsureSuccessStatusCode();
        var queued = (await mail.Content.ReadFromJsonAsync<DispatchDto>())!;
        Assert.Equal(DispatchState.Pending, queued.State);
        var eml = await client.GetStringAsync($"/api/dispatch/{queued.Id}/message"); Assert.Contains("test@example.invalid", eml);
        Assert.Equal(DispatchState.Pending, (await client.GetFromJsonAsync<List<DispatchDto>>("/api/dispatch"))!.Single().State);
    }
    [Fact] public async Task FailedBatchLeavesEveryInvoiceUnexported()
    {
        using var factory = new ApiFactory(); using var client = factory.CreateClient(); var first = await Create(client, "Valid"); var second = await Create(client, "Not submitted");
        first = await Advance(client, first, RequestStatus.Approved); first = await Advance(client, first, RequestStatus.Submitted);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync("/api/exports", new ExportRequest([new(first.Id, first.Version), new(second.Id, second.Version)]))).StatusCode);
        Assert.Equal(RequestStatus.Submitted, (await client.GetFromJsonAsync<InvoiceDto>($"/api/invoices/{first.Id}"))!.Status);
        Assert.Empty((await client.GetFromJsonAsync<List<ExportBatchDto>>("/api/exports"))!);
    }
    [Fact] public async Task MasterDataUpdatesAndCurrencyQuotesUseLastKnownRate()
    {
        using var factory = new ApiFactory(); using var client = factory.CreateClient();
        var item = new MasterDataInput { Kind = MasterDataKind.Customer, Code = "C1", Name = "Customer" };
        var response = await client.PostAsJsonAsync("/api/master-data", new SaveMasterData(item, 0)); response.EnsureSuccessStatusCode();
        var created = (await response.Content.ReadFromJsonAsync<MasterDataDto>())!; item.Name = "Modified";
        Assert.Equal(HttpStatusCode.OK, (await client.PutAsJsonAsync($"/api/master-data/{created.Id}", new SaveMasterData(item, 1))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PutAsJsonAsync($"/api/master-data/{created.Id}", new SaveMasterData(item, 1))).StatusCode);
        foreach (var rate in new[] { new ExchangeRateInput("HU_PS", "EUR", new(2026, 9, 20), 400), new ExchangeRateInput("HU_PS", "USD", new(2026, 9, 20), 350), new ExchangeRateInput("HU_PS", "EUR", new(2026, 9, 25), 410) })
            Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsJsonAsync("/api/exchange-rates", rate)).StatusCode);
        var quote = await client.GetFromJsonAsync<CurrencyQuote>("/api/exchange-rates/quote?company=HU_PS&from=EUR&to=USD&asOf=2026-09-23");
        Assert.Equal(decimal.Round(400m / 350, 8), quote!.Rate);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await client.GetAsync("/api/exchange-rates/quote?company=HU_PS&from=CHF&to=HUF&asOf=2026-09-23")).StatusCode);
    }
    [Fact] public async Task ForecastUpsertDoesNotDuplicateAndSeparatesCurrency()
    {
        using var factory = new ApiFactory(); using var client = factory.CreateClient();
        var data = new ForecastInput("HU_PS", "J1", 123, new(2026, 9, 1), "HUF", 100, 20);
        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsJsonAsync("/api/planning", data)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsJsonAsync("/api/planning", data with { Amount = 200 })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsJsonAsync("/api/planning", data with { Currency = "EUR" })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsJsonAsync("/api/planning", data with { Month = new(2026, 10, 1), Amount = 100, ActualAmount = 50 })).StatusCode);
        var report = (await client.GetFromJsonAsync<List<ForecastSummary>>("/api/planning?company=HU_PS&from=2026-01-01&to=2026-12-31"))!;
        Assert.Equal(2, report.Count); Assert.Equal(230, report.Single(x => x.Currency == "HUF").Remaining);
        var detail = (await client.GetFromJsonAsync<ForecastReport>("/api/planning/detail?company=HU_PS&from=2026-01-01&to=2026-12-31"))!;
        var huf = detail.Series.Single(x => x.Currency == "HUF");
        Assert.Equal(300, huf.Budget); Assert.Equal(70, huf.Actual); Assert.Equal(230, huf.Remaining); Assert.Equal(23.33m, huf.AchievementPercent);
        Assert.Equal([new DateOnly(2026, 9, 1), new DateOnly(2026, 10, 1)], huf.Periods.Select(x => x.Month).ToArray());
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/planning", data with { Month = new(2026, 9, 2) })).StatusCode);
    }
    [Fact] public async Task InvoiceSeniorPlanningUsesLegacyEightColumnPeriodsAndInvoiceAmount()
    {
        SeniorPlanningSourceRow[] rows =
        [
            new("J1","Job one",12,"Consulting",new(2026,6,1),10,true),
            new("J1","Job one",12,"Consulting",new(2026,9,1),20,false),
            new("J1","Job one",12,"Consulting",new(2026,11,1),30,false),
            new("J1","Job one",53,"Other planning resource",new(2026,9,1),15,false)
        ];
        using var factory = new ApiFactory(seniorPlanningRows: rows); using var client = factory.CreateClient();
        var request = new SeniorPlanningRequest { Company="HU_PS",Currency="HUF",PeriodicSettlement=true,InvoiceDate=new(2026,10,5),PeriodStart=new(2026,9,1),PeriodEnd=new(2026,10,1),Lines=[new("J1",12,40)] };
        var response = await client.PostAsJsonAsync("/api/planning/invoice", request); response.EnsureSuccessStatusCode();
        var report = (await response.Content.ReadFromJsonAsync<SeniorPlanningReport>())!;
        Assert.Equal(8, report.Columns.Count);
        Assert.Equal(["ACTUAL","ACTUAL","ACTUAL","Inv_SumOfNetAmount","Invoice period forecast","PLAN","PLAN","PLAN"], report.Columns.Select(x=>x.Type).ToArray());
        Assert.Equal([10m,0m,0m,40m,20m,30m,0m,0m], report.Rows.Single(x=>x.ResourceCode==12).Values);
        Assert.Equal([0m,0m,0m,0m,15m,0m,0m,0m], report.Rows.Single(x=>x.ResourceCode==53).Values);
    }
    [Fact] public async Task InvoiceSeniorPlanningUsesItsMonthlyCurrencyHistory()
    {
        SeniorPlanningSourceRow[] rows =
        [
            new("J1","Job one",4,"Accounting",new(2026,6,1),3600,true),
            new("J1","Job one",4,"Accounting",new(2026,9,1),7200,false)
        ];
        SeniorPlanningCurrencyRate[] rates = [new("EUR",new(2026,1,1),360)];
        using var factory = new ApiFactory(seniorPlanningRows: rows, seniorPlanningRates: rates); using var client = factory.CreateClient();
        var request = new SeniorPlanningRequest { Company="HU_PS",Currency="EUR",PeriodicSettlement=true,InvoiceDate=new(2026,10,5),PeriodStart=new(2026,9,1),PeriodEnd=new(2026,10,1),Lines=[new("J1",4,40)] };
        var response = await client.PostAsJsonAsync("/api/planning/invoice", request); response.EnsureSuccessStatusCode();
        var report = (await response.Content.ReadFromJsonAsync<SeniorPlanningReport>())!;
        Assert.Equal([10m,0m,0m,40m,20m,0m,0m,0m], Assert.Single(report.Rows).Values);
    }
    [Fact] public async Task RuleStateAndHistoryControlGeneration()
    {
        using var factory = new ApiFactory(); using var client = factory.CreateClient(); var template = await Create(client);
        var response = await client.PostAsJsonAsync("/api/rules", new SaveRule(new RuleInput { Name = "Paused", TemplateInvoiceId = template.Id, StartDate = new(2026, 9, 1), InvoiceDay = 30 }, 0)); response.EnsureSuccessStatusCode();
        var rule = (await response.Content.ReadFromJsonAsync<RuleDto>())!;
        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsJsonAsync($"/api/rules/{rule.Id}/state", new RuleStateChange(1, false, new(2026, 9, 20), "Szünet"))).StatusCode);
        var generated = await client.PostAsJsonAsync("/api/rules/generate", new GenerateRequest(new(2026, 9, 23))); generated.EnsureSuccessStatusCode();
        Assert.Equal(0, (await generated.Content.ReadFromJsonAsync<GenerationResult>())!.Created);
        Assert.Equal(2, (await client.GetFromJsonAsync<List<RuleAuditDto>>($"/api/rules/{rule.Id}/history"))!.Count);
    }
    [Fact] public async Task FinanceCannotCreateOrChangeMasterData()
    {
        using var factory = new ApiFactory(UserRole.Finance); using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync("/api/invoices", DomainTests.Input())).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync("/api/master-data", new SaveMasterData(new() { Code = "X", Name = "X" }, 0))).StatusCode);
    }
    [Fact] public async Task ManagerNeedsEveryJobGrantAndCannotSeeUnrelatedInvoice()
    {
        using var factory = new ApiFactory(UserRole.Manager, "manager-1"); using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync("/api/invoices", DomainTests.Input())).StatusCode);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<BillingDbContext>();
            db.JobAccess.Add(new JobAccess { Subject = "manager-1", Company = "HU_PS", JobNumber = "TEST-JOB", CanEdit = true });
            var unrelated = new Invoice { Id = 12345, Name = "Hidden", CustomerName = "Hidden", Company = "HU_PS", Currency = "HUF", InvoiceDate = new(2026, 9, 1), CreatedBy = "someone-else", GenerationKey = "hidden", Data = DomainTests.Input("Hidden"), Totals = InvoicePolicy.Calculate(DomainTests.Input()) };
            unrelated.Data.Lines[0].JobNumber = "SECRET-JOB"; db.Invoices.Add(unrelated); await db.SaveChangesAsync();
        }
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync("/api/invoices", DomainTests.Input())).StatusCode);
        var listing = (await client.GetFromJsonAsync<PagedResult<InvoiceSummary>>("/api/invoices"))!; Assert.Equal(1, listing.Total);
    }
    [Fact] public async Task StandaloneRulesUseTheirOwnJobsForReadAndWriteAuthorization()
    {
        using var factory = new ApiFactory(UserRole.Manager, "rule-manager"); using var client = factory.CreateClient();
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<BillingDbContext>();
            db.JobAccess.Add(new JobAccess { Subject = "rule-manager", Company = "HU_PS", JobNumber = "TEST-JOB", CanEdit = true });
            var hiddenInput = DomainTests.Input("Hidden rule data"); hiddenInput.Lines[0].JobNumber = "SECRET-JOB";
            db.Rules.Add(new BillingRule { Id = 12345, Name = "Hidden standalone rule", Company = "HU_PS", CreatedBy = "other-user", Version = 1,
                Data = new RuleInput { Name = "Hidden standalone rule", Invoice = hiddenInput, StartDate = new(2026, 10, 1), InvoiceDay = 1 } });
            await db.SaveChangesAsync();
        }
        var allowed = new RuleInput { Name = "Allowed standalone rule", Invoice = DomainTests.Input("Allowed rule data"), StartDate = new(2026, 10, 1), InvoiceDay = 1 };
        var createdResponse = await client.PostAsJsonAsync("/api/rules", new SaveRule(allowed, 0)); createdResponse.EnsureSuccessStatusCode();
        var created = (await createdResponse.Content.ReadFromJsonAsync<RuleDto>())!;
        var list = (await client.GetFromJsonAsync<List<RuleDto>>("/api/rules"))!;
        Assert.Equal(created.Id, Assert.Single(list).Id);
        created.Input.Invoice!.Lines[0].JobNumber = "SECRET-JOB";
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PutAsJsonAsync($"/api/rules/{created.Id}", new SaveRule(created.Input, created.Version))).StatusCode);
    }
    [Fact] public async Task SavedCalculationIsNotRecomputedOnRead()
    {
        using var factory = new ApiFactory(); using var client = factory.CreateClient(); var created = await Create(client);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<BillingDbContext>(); var row = await db.Invoices.SingleAsync();
            row.Totals = row.Totals with { Gross = 123.45m }; await db.SaveChangesAsync();
        }
        Assert.Equal(123.45m, (await client.GetFromJsonAsync<InvoiceDto>($"/api/invoices/{created.Id}"))!.Totals.Gross);
    }
}
