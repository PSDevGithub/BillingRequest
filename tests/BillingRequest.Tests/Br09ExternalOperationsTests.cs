using System.Net;
using System.Net.Http.Json;
using System.Text;
using BillingRequest.Contracts;
using BillingRequest.Infrastructure;
using Microsoft.Extensions.Options;

namespace BillingRequest.Tests;

public sealed class Br09ExternalOperationsTests
{
    private static ExternalOperationsSnapshot Snapshot(IReadOnlyList<ExternalLedgerRow> ledger, IReadOnlyList<ExternalPlanningRow>? planning = null)
        => new("test-integrations", DateTimeOffset.UtcNow, ledger, planning ?? []);

    [Fact]
    public async Task LoadCompletesLedgerAttachesPdfImportsPlanningAndIsIdempotent()
    {
        var initial = Snapshot([]);
        using var factory = new ApiFactory(externalSnapshot: initial); using var client = factory.CreateClient();
        var exported = await Exported(client, "BR09 complete");
        var pdf = Convert.ToBase64String(Encoding.ASCII.GetBytes("%PDF-1.7\nBR09 test"));
        var planning = new ExternalPlanningRow("sp-1", new("HU_PS", "TEST-JOB", 123, new(2026, 9, 1), "HUF", 1000, 250), DateTimeOffset.UtcNow);
        factory.SetExternalSnapshot(Snapshot([new("ledger-1", "HU_PS", exported.ExternalId, "DOC-09", "DOC-09.pdf", pdf)], [planning]));

        var first = await (await client.PostAsync("/api/external-operations/load", null)).Content.ReadFromJsonAsync<IntegrationRunDetails>();
        Assert.NotNull(first); Assert.Equal("Succeeded", first.Run.Status); Assert.Equal(1, first.Run.LedgerCompleted); Assert.Equal(1, first.Run.DocumentsAttached); Assert.Equal(1, first.Run.PlanningUpserted);
        var completed = await client.GetFromJsonAsync<InvoiceDto>($"/api/invoices/{exported.Id}");
        Assert.Equal(RequestStatus.Completed, completed!.Status); Assert.Equal("DOC-09", completed.DocumentNumber);
        Assert.Contains(completed.History, x => x.Action == "LedgerImported"); Assert.Contains(completed.History, x => x.Action == "ExternalDocumentAttached");
        Assert.Empty((await client.GetFromJsonAsync<List<DispatchDto>>("/api/dispatch"))!); // Historical/external import must never trigger delivery.
        var attachment = Assert.Single((await client.GetFromJsonAsync<List<AttachmentDto>>($"/api/invoices/{exported.Id}/attachments"))!);
        Assert.Equal("%PDF-1.7\nBR09 test", await client.GetStringAsync($"/api/attachments/{attachment.Id}"));
        Assert.Equal(1000, (await client.GetFromJsonAsync<ForecastReport>("/api/planning/detail?company=HU_PS&from=2026-01-01&to=2026-12-31"))!.Series.Single().Budget);

        var repeated = await (await client.PostAsync("/api/external-operations/load", null)).Content.ReadFromJsonAsync<IntegrationRunDetails>();
        Assert.NotNull(repeated); Assert.Equal("Succeeded", repeated.Run.Status); Assert.Equal(0, repeated.Run.LedgerCompleted); Assert.Equal(0, repeated.Run.DocumentsAttached);
        Assert.Single((await client.GetFromJsonAsync<List<AttachmentDto>>($"/api/invoices/{exported.Id}/attachments"))!);
    }

    [Fact]
    public async Task LoadRequestsOnlyExportedInvoicesFromTheExternalSource()
    {
        using var factory = new ApiFactory(externalSnapshot: Snapshot([]));
        using var client = factory.CreateClient();
        await client.PostAsJsonAsync("/api/invoices", DomainTests.Input("Not exported"));
        var exported = await Exported(client, "External candidate");

        (await client.PostAsync("/api/external-operations/load", null)).EnsureSuccessStatusCode();

        var candidate = Assert.Single(factory.ExternalCandidates);
        Assert.Equal(exported.Input.Company, candidate.Company);
        Assert.Equal(exported.ExternalId, candidate.ExternalId);
    }

    [Fact]
    public async Task ForeignCompanyAndInvalidPdfAreIsolatedWithoutAttachingDocument()
    {
        using var factory = new ApiFactory(externalSnapshot: Snapshot([])); using var client = factory.CreateClient();
        var exported = await Exported(client, "BR09 foreign");
        factory.SetExternalSnapshot(Snapshot([
            new("foreign", "HU_AAPS", exported.ExternalId, "DOC-X", "x.pdf", Convert.ToBase64String("%PDF-x"u8.ToArray())),
            new("bad-pdf", "HU_PS", exported.ExternalId, "DOC-OK", "not-pdf.txt", Convert.ToBase64String("bad"u8.ToArray()))]));
        var result = await (await client.PostAsync("/api/external-operations/load", null)).Content.ReadFromJsonAsync<IntegrationRunDetails>();
        Assert.NotNull(result); Assert.Equal("PartiallySucceeded", result.Run.Status); Assert.Equal(2, result.Run.Errors);
        Assert.Empty((await client.GetFromJsonAsync<List<AttachmentDto>>($"/api/invoices/{exported.Id}/attachments"))!);
        Assert.Equal("DOC-OK", (await client.GetFromJsonAsync<InvoiceDto>($"/api/invoices/{exported.Id}"))!.DocumentNumber);
    }

    [Fact]
    public async Task ConflictingStableDocumentAndPlanningKeysAreRejected()
    {
        using var factory = new ApiFactory(externalSnapshot: Snapshot([])); using var client = factory.CreateClient();
        var first = await Exported(client, "BR09 first"); var second = await Exported(client, "BR09 second");
        var pdf = Convert.ToBase64String("%PDF-one"u8.ToArray());
        factory.SetExternalSnapshot(Snapshot([new("doc-stable", "HU_PS", first.ExternalId, "D1", "D1.pdf", pdf)], [new("plan-stable", new("HU_PS", "TEST-JOB", 99, new(2026, 10, 1), "EUR", 10, 2))]));
        (await client.PostAsync("/api/external-operations/load", null)).EnsureSuccessStatusCode();
        factory.SetExternalSnapshot(Snapshot([new("doc-stable", "HU_PS", second.ExternalId, "D2", "D2.pdf", pdf)], [new("plan-stable", new("HU_PS", "OTHER", 99, new(2026, 10, 1), "EUR", 10, 2))]));
        var result = await (await client.PostAsync("/api/external-operations/load", null)).Content.ReadFromJsonAsync<IntegrationRunDetails>();
        Assert.NotNull(result); Assert.Equal("PartiallySucceeded", result.Run.Status); Assert.Equal(2, result.Run.Errors);
        Assert.Equal(RequestStatus.Exported, (await client.GetFromJsonAsync<InvoiceDto>($"/api/invoices/{second.Id}"))!.Status);
    }

    [Fact]
    public async Task SourceOutageAndRecoveredRetryAreVisible()
    {
        var snapshot = Snapshot([]); using var factory = new ApiFactory(externalSnapshot: snapshot); using var client = factory.CreateClient();
        factory.SetExternalFailure(new IOException("test endpoint unavailable"));
        var failed = await (await client.PostAsync("/api/external-operations/load", null)).Content.ReadFromJsonAsync<IntegrationRunDetails>();
        Assert.Equal("Failed", failed!.Run.Status); Assert.Single(failed.Errors);
        factory.SetExternalSnapshot(snapshot);
        Assert.Equal("Succeeded", (await (await client.PostAsync("/api/external-operations/load", null)).Content.ReadFromJsonAsync<IntegrationRunDetails>())!.Run.Status);
        Assert.Equal(["Succeeded", "Failed"], (await client.GetFromJsonAsync<List<IntegrationRunDto>>("/api/external-operations/runs"))!.Take(2).Select(x => x.Status).ToArray());
    }

    [Fact]
    public async Task LoadRequiresFinanceRole()
    {
        using var factory = new ApiFactory(UserRole.Manager, externalSnapshot: Snapshot([])); using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsync("/api/external-operations/load", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/external-operations/runs")).StatusCode);
    }

    [Fact]
    public async Task JsonAdapterReadsTheConfiguredContractWithoutGuessing()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "br09-" + Guid.NewGuid().ToString("N") + ".json");
        var expected = Snapshot([new("ledger-json", "HU_PS", "42_BILLREQ", "DOC-42")], [new("plan-json", new("HU_PS", "J42", 42, new(2026, 9, 1), "EUR", 12, 3))]);
        try
        {
            await File.WriteAllTextAsync(path, System.Text.Json.JsonSerializer.Serialize(expected));
            var actual = await new JsonExternalOperationsSource(Options.Create(new ExternalOperationsOptions { SnapshotPath = path })).Fetch([], default);
            Assert.Equal("DOC-42", Assert.Single(actual.Ledger).DocumentNumber);
            Assert.Equal(12, Assert.Single(actual.Planning).Input.Amount);
        }
        finally { if (File.Exists(path)) File.Delete(path); }
    }

    private static async Task<InvoiceDto> Exported(HttpClient client, string name)
    {
        var input = DomainTests.Input(name);
        input.CustomerDimension = "DIM-TEST"; input.RecipientEmail = "test@example.invalid"; input.Lines[0].ResourceCode = 123;
        var invoice = (await (await client.PostAsJsonAsync("/api/invoices", input)).Content.ReadFromJsonAsync<InvoiceDto>())!;
        invoice = (await (await client.PostAsJsonAsync($"/api/invoices/{invoice.Id}/status", new TransitionRequest(RequestStatus.Approved, invoice.Version))).Content.ReadFromJsonAsync<InvoiceDto>())!;
        invoice = (await (await client.PostAsJsonAsync($"/api/invoices/{invoice.Id}/status", new TransitionRequest(RequestStatus.Submitted, invoice.Version))).Content.ReadFromJsonAsync<InvoiceDto>())!;
        (await client.PostAsJsonAsync("/api/exports", new ExportRequest([new(invoice.Id, invoice.Version)]))).EnsureSuccessStatusCode();
        return (await client.GetFromJsonAsync<InvoiceDto>($"/api/invoices/{invoice.Id}"))!;
    }
}
