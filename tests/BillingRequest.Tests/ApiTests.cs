using System.Net;
using System.Net.Http.Json;
using BillingRequest.Contracts;
using BillingRequest.Infrastructure;
using BillingRequest.Application;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
namespace BillingRequest.Tests;

public sealed class ApiFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection connection = new("Data Source=:memory:");
    private readonly UserRole? role;
    private readonly string subject;
    private readonly TestReferenceSource? referenceSource;
    private readonly TestExternalOperationsSource? externalSource;
    private readonly TestSeniorPlanningSource? seniorPlanningSource;
    public ApiFactory(UserRole? role = null, string subject = "test-user", ReferenceDataSnapshot? referenceSnapshot = null, ExternalOperationsSnapshot? externalSnapshot = null, IReadOnlyList<SeniorPlanningSourceRow>? seniorPlanningRows = null, IReadOnlyList<SeniorPlanningCurrencyRate>? seniorPlanningRates = null) { this.role = role; this.subject = subject; referenceSource = referenceSnapshot == null ? null : new(referenceSnapshot); externalSource = externalSnapshot == null ? null : new(externalSnapshot); seniorPlanningSource = seniorPlanningRows == null ? null : new(seniorPlanningRows,seniorPlanningRates??[]); connection.Open(); }
    public void SetReferenceSnapshot(ReferenceDataSnapshot snapshot) { var source = referenceSource ?? throw new InvalidOperationException("No test reference source configured."); source.Snapshot = snapshot; source.Failure = null; }
    public void SetReferenceFailure(Exception exception) => (referenceSource ?? throw new InvalidOperationException("No test reference source configured.")).Failure = exception;
    private sealed record TestUser(string Id, UserRole Role) : ICurrentUser;
    private sealed class TestReferenceSource(ReferenceDataSnapshot snapshot) : IReferenceDataSource { public ReferenceDataSnapshot Snapshot { get; set; } = snapshot; public Exception? Failure { get; set; } public Task<ReferenceDataSnapshot> Fetch(CancellationToken ct) => Failure == null ? Task.FromResult(Snapshot) : Task.FromException<ReferenceDataSnapshot>(Failure); }
    public void SetExternalSnapshot(ExternalOperationsSnapshot snapshot) { var source = externalSource ?? throw new InvalidOperationException("No external operations source configured."); source.Snapshot = snapshot; source.Failure = null; }
    public void SetExternalFailure(Exception exception) => (externalSource ?? throw new InvalidOperationException("No external operations source configured.")).Failure = exception;
    public IReadOnlyList<ExternalLedgerCandidate> ExternalCandidates => externalSource?.Candidates ?? [];
    private sealed class TestExternalOperationsSource(ExternalOperationsSnapshot snapshot) : IExternalOperationsSource
    {
        public ExternalOperationsSnapshot Snapshot { get; set; } = snapshot;
        public Exception? Failure { get; set; }
        public IReadOnlyList<ExternalLedgerCandidate> Candidates { get; private set; } = [];
        public Task<ExternalOperationsSnapshot> Fetch(IReadOnlyList<ExternalLedgerCandidate> candidates, CancellationToken ct)
        {
            Candidates = candidates;
            return Failure == null ? Task.FromResult(Snapshot) : Task.FromException<ExternalOperationsSnapshot>(Failure);
        }
    }
    private sealed class TestSeniorPlanningSource(IReadOnlyList<SeniorPlanningSourceRow> rows,IReadOnlyList<SeniorPlanningCurrencyRate> rates) : ISeniorPlanningSource { public Task<SeniorPlanningSourceSnapshot> Read(IReadOnlyList<string> jobs, DateOnly from, DateOnly to,string currency,CancellationToken ct) => Task.FromResult(new SeniorPlanningSourceSnapshot(rows.Where(x=>jobs.Contains(x.JobNumber,StringComparer.OrdinalIgnoreCase)&&x.Month>=from&&x.Month<=to).ToArray(),rates)); }
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("BillingRequest:SettingsProfile", "Sqlite");
        builder.UseSetting("Generation:Enabled", "false");
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<BillingDbContext>();
            services.RemoveAll<DbContextOptions<BillingDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<BillingDbContext>>();
            services.AddDbContext<BillingDbContext>(options => options.UseSqlite(connection));
            if (role.HasValue) { services.RemoveAll<ICurrentUser>(); services.AddScoped<ICurrentUser>(_ => new TestUser(subject, role.Value)); }
            if (referenceSource != null) { services.RemoveAll<IReferenceDataSource>(); services.AddSingleton<IReferenceDataSource>(referenceSource); }
            if (externalSource != null) { services.RemoveAll<IExternalOperationsSource>(); services.AddSingleton<IExternalOperationsSource>(externalSource); }
            if (seniorPlanningSource != null) { services.RemoveAll<ISeniorPlanningSource>(); services.AddSingleton<ISeniorPlanningSource>(seniorPlanningSource); }
        });
    }
    protected override void Dispose(bool disposing) { base.Dispose(disposing); if (disposing) connection.Dispose(); }
}

public sealed class ApiTests
{
    [Fact] public async Task RulePreviewCanStartTodayForAnOlderRuleAndRejectsOverflowDates()
    {
        using var factory = new ApiFactory(); using var client = factory.CreateClient();
        var rule = new RuleInput { Name = "Old calendar", TemplateInvoiceId = 12345, StartDate = new(2020, 1, 1), InvoiceDay = 30 };
        var response = await client.PostAsJsonAsync("/api/rules/preview?from=2026-09-01", rule);
        response.EnsureSuccessStatusCode(); var dates = (await response.Content.ReadFromJsonAsync<List<DateOnly>>())!;
        Assert.Equal(new DateOnly(2026, 9, 30), dates[0]);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/rules/preview?from=9999-01-01", rule)).StatusCode);
    }
    [Fact] public async Task RuleEditSchedulesStateWithoutChangingCalendarAndInvalidScheduleIsAtomic()
    {
        using var factory = new ApiFactory(); using var client = factory.CreateClient(); var template = await Create(client, "Scheduled edit template");
        var input = new RuleInput { Name = "Scheduled edit", TemplateInvoiceId = template.Id, StartDate = new(2026, 9, 1), InvoiceDay = 30, CreateDaysBefore = 0 };
        var created = (await (await client.PostAsJsonAsync("/api/rules", new SaveRule(input, 0))).Content.ReadFromJsonAsync<RuleDto>())!;
        input.Name = "Edited and scheduled";
        var response = await client.PutAsJsonAsync($"/api/rules/{created.Id}", new SaveRule(input, created.Version, new(false, new(2099, 10, 1), "Future disable")));
        response.EnsureSuccessStatusCode(); var saved = (await response.Content.ReadFromJsonAsync<RuleDto>())!;
        Assert.Equal(new DateOnly(2026, 9, 1), saved.Input.StartDate); Assert.True(saved.Input.Active); Assert.True(saved.EffectiveActive);
        Assert.False(saved.LastStatus!.Active); Assert.Equal(new DateOnly(2099, 10, 1), saved.LastStatus.EffectiveFrom);
        input.Name = "Must not save";
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PutAsJsonAsync($"/api/rules/{created.Id}", new SaveRule(input, saved.Version, new(false, new(2025, 1, 1), "Invalid date")))).StatusCode);
        var current = Assert.Single((await client.GetFromJsonAsync<List<RuleDto>>("/api/rules"))!);
        Assert.Equal("Edited and scheduled", current.Input.Name); Assert.Equal(saved.Version, current.Version);
    }

    [Fact] public async Task GeneratedRuleCannotBeArchivedAndReportsItsDeleteRestriction()
    {
        using var factory = new ApiFactory(); using var client = factory.CreateClient(); var template = await Create(client, "Archive guard template");
        var input = new RuleInput { Name = "Archive guarded", TemplateInvoiceId = template.Id, StartDate = new(2026, 9, 1), InvoiceDay = 30, CreateDaysBefore = 0 };
        var rule = (await (await client.PostAsJsonAsync("/api/rules", new SaveRule(input, 0))).Content.ReadFromJsonAsync<RuleDto>())!;
        Assert.False(rule.HasGeneratedInvoices);
        (await client.PostAsJsonAsync("/api/rules/generate", new GenerateRequest(new(2026, 9, 30)))).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync($"/api/rules/{rule.Id}/archive", new VersionRequest(rule.Version))).StatusCode);
        Assert.True(Assert.Single((await client.GetFromJsonAsync<List<RuleDto>>("/api/rules"))!).HasGeneratedInvoices);
    }
    [Fact] public async Task ApprovalSavesEditedInputAndStatusTogether()
    {
        using var factory = new ApiFactory(); using var client = factory.CreateClient();
        var original = await Create(client, "Approve edited form");
        original.Input.Lines[0].Quantity = 3;
        var response = await client.PostAsJsonAsync($"/api/invoices/{original.Id}/status", new TransitionRequest(RequestStatus.Approved, original.Version, Input: original.Input));
        response.EnsureSuccessStatusCode(); var approved = (await response.Content.ReadFromJsonAsync<InvoiceDto>())!;
        Assert.Equal(RequestStatus.Approved, approved.Status); Assert.Equal(3, approved.Input.Lines[0].Quantity); Assert.Equal(30000, approved.Totals.Net);
        Assert.Contains(approved.History, x => x.Action == "Modified"); Assert.Equal("StatusChanged", approved.History.Last().Action);
        var tampered = approved.Input; tampered.Lines[0].Quantity = 99;
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync($"/api/invoices/{original.Id}/status", new TransitionRequest(RequestStatus.Submitted, approved.Version, Input: tampered))).StatusCode);
        Assert.Equal(3, (await client.GetFromJsonAsync<InvoiceDto>($"/api/invoices/{original.Id}"))!.Input.Lines[0].Quantity);
    }

    [Fact] public async Task InvalidEditedApprovalLeavesOriginalUnchanged()
    {
        using var factory = new ApiFactory(); using var client = factory.CreateClient();
        var original = await Create(client, "Invalid approval"); original.Input.Lines[0].Quantity = 0;
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync($"/api/invoices/{original.Id}/status", new TransitionRequest(RequestStatus.Approved, original.Version, Input: original.Input))).StatusCode);
        var current = (await client.GetFromJsonAsync<InvoiceDto>($"/api/invoices/{original.Id}"))!;
        Assert.Equal(RequestStatus.Created, current.Status); Assert.Equal(original.Version, current.Version); Assert.Equal(2, current.Input.Lines[0].Quantity);
    }
    [Fact] public async Task SaveAsUsesUnsavedFormWithoutChangingOriginalOrCopyingDeadline()
    {
        using var factory = new ApiFactory(); using var client = factory.CreateClient();
        var original = await Create(client, "Original saved form");
        var draft = original.Input; draft.Name = "New copy name"; draft.Lines[0].Quantity = 7; draft.InvoiceDeadline = new(2026, 12, 1);
        var response = await client.PostAsJsonAsync($"/api/invoices/{original.Id}/copy", new CopyInvoiceRequest(draft));
        response.EnsureSuccessStatusCode();
        var copy = (await response.Content.ReadFromJsonAsync<InvoiceDto>())!;
        Assert.Equal("New copy name", copy.Input.Name); Assert.Equal(7, copy.Input.Lines[0].Quantity); Assert.Null(copy.Input.InvoiceDeadline);
        Assert.Equal(RequestStatus.Created, copy.Status); Assert.Null(copy.RuleId); Assert.False(copy.Posted);
        var saved = (await client.GetFromJsonAsync<InvoiceDto>($"/api/invoices/{original.Id}"))!;
        Assert.Equal("Original saved form", saved.Input.Name); Assert.Equal(2, saved.Input.Lines[0].Quantity); Assert.Equal(original.Version, saved.Version);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync($"/api/invoices/{original.Id}/copy", new CopyInvoiceRequest(draft))).StatusCode);
    }
    [Theory] [InlineData(false, 3)] [InlineData(true, 2)]
    public async Task RecurrenceRespectsFixedInvoiceSelection(bool fixedInvoice, int expectedQuantity)
    {
        using var factory = new ApiFactory(); using var client = factory.CreateClient();
        var template = await Create(client, "Eredeti sablon");
        var rule = new RuleInput { Name = "Folytatódó szabály", TemplateInvoiceId = template.Id, StartDate = new(2026, 10, 1), InvoiceDay = 1, CreateDaysBefore = 0, FixedInvoice = fixedInvoice };
        (await client.PostAsJsonAsync("/api/rules", new SaveRule(rule, 0))).EnsureSuccessStatusCode();
        var first = await (await client.PostAsJsonAsync("/api/rules/generate", new GenerateRequest(new(2026, 10, 1)))).Content.ReadFromJsonAsync<GenerationResult>();
        var invoice = (await client.GetFromJsonAsync<InvoiceDto>($"/api/invoices/{Assert.Single(first!.InvoiceIds)}"))!;
        invoice.Input.Lines[0].Quantity = 3;
        (await client.PutAsJsonAsync($"/api/invoices/{invoice.Id}", new SaveInvoice(invoice.Input, invoice.Version))).EnsureSuccessStatusCode();
        var next = await (await client.PostAsJsonAsync("/api/rules/generate", new GenerateRequest(new(2026, 11, 1)))).Content.ReadFromJsonAsync<GenerationResult>();
        var generated = (await client.GetFromJsonAsync<InvoiceDto>($"/api/invoices/{Assert.Single(next!.InvoiceIds)}"))!;
        Assert.Equal(expectedQuantity, generated.Input.Lines[0].Quantity); Assert.Equal(expectedQuantity * 10000, generated.Totals.Net);
    }
    [Fact] public async Task StandaloneRuleOwnsEditableInvoiceDataAndSupportsCopyAndGeneration()
    {
        using var factory = new ApiFactory(); using var client = factory.CreateClient();
        var blueprint = DomainTests.Input("Standalone blueprint");
        var input = new RuleInput { Name = "Standalone lifecycle", Invoice = blueprint, StartDate = new(2026, 10, 1), InvoiceDay = 1, CreateDaysBefore = 0, FixedInvoice = true };
        var response = await client.PostAsJsonAsync("/api/rules", new SaveRule(input, 0));
        response.EnsureSuccessStatusCode(); var created = (await response.Content.ReadFromJsonAsync<RuleDto>())!;
        Assert.Null(created.Input.TemplateInvoiceId); Assert.Equal(blueprint.CustomerName, created.Input.Invoice!.CustomerName); Assert.False(created.HasGeneratedInvoices);
        Assert.Equal(created.Id, (await client.GetFromJsonAsync<RuleDto>($"/api/rules/{created.Id}"))!.Id);

        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync("/api/rules", new SaveRule(input, 0))).StatusCode);
        var copiedResponse = await client.PostAsJsonAsync($"/api/rules/{created.Id}/copy", new CopyRuleRequest("Standalone copy", created.Version));
        copiedResponse.EnsureSuccessStatusCode(); var copied = (await copiedResponse.Content.ReadFromJsonAsync<RuleDto>())!;
        Assert.False(copied.Input.Active); Assert.Null(copied.Input.TemplateInvoiceId); Assert.NotEqual(created.Id, copied.Id);

        created.Input.Invoice!.Lines[0].Quantity = 4;
        var editedResponse = await client.PutAsJsonAsync($"/api/rules/{created.Id}", new SaveRule(created.Input, created.Version));
        editedResponse.EnsureSuccessStatusCode(); var edited = (await editedResponse.Content.ReadFromJsonAsync<RuleDto>())!;
        var generatedResult = (await (await client.PostAsJsonAsync("/api/rules/generate", new GenerateRequest(new(2026, 10, 1)))).Content.ReadFromJsonAsync<GenerationResult>())!;
        var generated = (await client.GetFromJsonAsync<InvoiceDto>($"/api/invoices/{Assert.Single(generatedResult.InvoiceIds)}"))!;
        Assert.Equal(4, generated.Input.Lines[0].Quantity); Assert.Equal(40000m, generated.Totals.Net); Assert.Equal(created.Id, generated.RuleId);

        var loaded = (await client.GetFromJsonAsync<RuleDto>($"/api/rules/{created.Id}"))!;
        Assert.True(loaded.HasGeneratedInvoices); Assert.Single(loaded.GeneratedInvoices!);
        var history = (await client.GetFromJsonAsync<List<RuleAuditDto>>($"/api/rules/{created.Id}/history"))!;
        Assert.Contains(history, x => x.Action == "Created"); Assert.Contains(history, x => x.Action == "Modified");
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync($"/api/rules/{created.Id}/archive", new VersionRequest(edited.Version))).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsJsonAsync($"/api/rules/{copied.Id}/archive", new VersionRequest(copied.Version))).StatusCode);
    }
    [Fact] public async Task TemplateRulePersistsSnapshotAndDoesNotDependOnLaterTemplateEdits()
    {
        using var factory = new ApiFactory(); using var client = factory.CreateClient();
        var template = await Create(client, "Snapshot source");
        var input = new RuleInput { Name = "Snapshot rule", TemplateInvoiceId = template.Id, StartDate = new(2026, 11, 1), InvoiceDay = 1, CreateDaysBefore = 0, FixedInvoice = true };
        var rule = (await (await client.PostAsJsonAsync("/api/rules", new SaveRule(input, 0))).Content.ReadFromJsonAsync<RuleDto>())!;
        Assert.Equal(2, rule.Input.Invoice!.Lines[0].Quantity);
        template.Input.Lines[0].Quantity = 9;
        (await client.PutAsJsonAsync($"/api/invoices/{template.Id}", new SaveInvoice(template.Input, template.Version))).EnsureSuccessStatusCode();
        var generatedResult = (await (await client.PostAsJsonAsync("/api/rules/generate", new GenerateRequest(new(2026, 11, 1)))).Content.ReadFromJsonAsync<GenerationResult>())!;
        var generated = (await client.GetFromJsonAsync<InvoiceDto>($"/api/invoices/{Assert.Single(generatedResult.InvoiceIds)}"))!;
        Assert.Equal(2, generated.Input.Lines[0].Quantity);
    }
    [Fact] public async Task PreservesLegacyCustomerAndPostalFields()
    {
        using var factory = new ApiFactory(); using var client = factory.CreateClient();
        var input = DomainTests.Input(); input.RegisteredAddress = "Registered test address"; input.RegisteredPostCode = "TEST-1";
        input.RecipientName = "Recipient company"; input.RecipientPerson = "Test recipient"; input.PostalCountry = "HU"; input.PostalCity = "Test city"; input.PostalCode = "TEST-2";
        input.RecipientEmail = "one@example.invalid;two@example.invalid"; input.InvoiceDeadline = new(2026, 10, 1);
        var created = await (await client.PostAsJsonAsync("/api/invoices", input)).Content.ReadFromJsonAsync<InvoiceDto>();
        var saved = (await client.GetFromJsonAsync<InvoiceDto>($"/api/invoices/{created!.Id}"))!.Input;
        Assert.Equal(input.RegisteredAddress, saved.RegisteredAddress); Assert.Equal(input.RegisteredPostCode, saved.RegisteredPostCode);
        Assert.Equal(input.RecipientPerson, saved.RecipientPerson); Assert.Equal(input.PostalCity, saved.PostalCity); Assert.Equal(input.RecipientEmail, saved.RecipientEmail); Assert.Equal(input.InvoiceDeadline, saved.InvoiceDeadline);
    }
    private static async Task<InvoiceDto> Create(HttpClient client, string name = "API teszt")
    {
        var response = await client.PostAsJsonAsync("/api/invoices", DomainTests.Input(name));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<InvoiceDto>())!;
    }
    [Fact] public async Task LoadsInvoicesAndRulesByPublicLegacyIdentity()
    {
        using var factory = new ApiFactory(); using var client = factory.CreateClient();
        var invoice = await Create(client, "Public numeric identity");
        var invoiceByNumber = await client.GetFromJsonAsync<InvoiceDto>($"/api/invoices/by-number/{invoice.Number}");
        Assert.Equal(invoice.Id, invoiceByNumber!.Id);

        var input = new RuleInput { Name = "Public numeric rule identity", TemplateInvoiceId = invoice.Id, StartDate = new(2026, 10, 1), InvoiceDay = 1 };
        var response = await client.PostAsJsonAsync("/api/rules", new SaveRule(input, 0));
        response.EnsureSuccessStatusCode(); var rule = (await response.Content.ReadFromJsonAsync<RuleDto>())!;
        var ruleByNumber = await client.GetFromJsonAsync<RuleDto>($"/api/rules/by-number/{rule.Number}");
        Assert.Equal(rule.Id, ruleByNumber!.Id);
        var templateByNumber = await client.GetFromJsonAsync<InvoiceDto>($"/api/rule-templates/by-number/{invoice.Number}");
        Assert.Equal(invoice.Id, templateByNumber!.Id);
    }
    [Fact] public async Task SavesReloadsUpdatesAndAudits()
    {
        using var factory = new ApiFactory(); using var client = factory.CreateClient();
        var created = await Create(client);
        created.Input.Lines[0].Quantity = 3;
        var response = await client.PutAsJsonAsync($"/api/invoices/{created.Id}", new SaveInvoice(created.Input, created.Version));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var saved = (await client.GetFromJsonAsync<InvoiceDto>($"/api/invoices/{created.Id}"))!;
        Assert.Equal(2, saved.Version); Assert.Equal(2, saved.History.Count); Assert.Equal(30000m, saved.Totals.Net);
        Assert.All(saved.History, entry => Assert.Equal("local-developer", entry.Actor));
    }
    [Fact] public async Task RejectsStaleWriteWithoutChangingPersistedData()
    {
        using var factory = new ApiFactory(); using var client = factory.CreateClient(); var created = await Create(client);
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync($"/api/invoices/{created.Id}/status", new TransitionRequest(RequestStatus.Approved, created.Version))).StatusCode);
        var stale = await client.PutAsJsonAsync($"/api/invoices/{created.Id}", new SaveInvoice(created.Input, created.Version));
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
        var loaded = (await client.GetFromJsonAsync<InvoiceDto>($"/api/invoices/{created.Id}"))!;
        Assert.Equal(RequestStatus.Approved, loaded.Status); Assert.Equal(2, loaded.History.Count);
    }
    [Fact] public async Task RejectsDuplicateNamesAndInvalidInput()
    {
        using var factory = new ApiFactory(); using var client = factory.CreateClient(); await Create(client);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync("/api/invoices", DomainTests.Input("api teszt"))).StatusCode);
        var input = DomainTests.Input(); input.Lines[0].Quantity = -1;
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/invoices", input)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync("/api/invoices?page=0")).StatusCode);
    }
    [Fact] public async Task WorkflowCannotSkipApprovalOrExport()
    {
        using var factory = new ApiFactory(); using var client = factory.CreateClient(); var created = await Create(client);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync($"/api/invoices/{created.Id}/status", new TransitionRequest(RequestStatus.Completed, 1))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync($"/api/invoices/{created.Id}/status", new TransitionRequest(RequestStatus.Submitted, 1))).StatusCode);
    }
    [Fact] public async Task ApprovalRequiresAcceptedSeniorPlanningForecastExceptForNch()
    {
        using var factory = new ApiFactory(); using var client = factory.CreateClient();
        var input = DomainTests.Input("Forecast acceptance"); input.ForecastAccepted=false;
        var created = (await (await client.PostAsJsonAsync("/api/invoices",input)).Content.ReadFromJsonAsync<InvoiceDto>())!;
        Assert.Equal(HttpStatusCode.Conflict,(await client.PostAsJsonAsync($"/api/invoices/{created.Id}/status",new TransitionRequest(RequestStatus.Approved,created.Version))).StatusCode);
        input.Name="NCH forecast acceptance";input.InvoiceType="NCH";
        var nch=(await (await client.PostAsJsonAsync("/api/invoices",input)).Content.ReadFromJsonAsync<InvoiceDto>())!;
        Assert.Equal(HttpStatusCode.OK,(await client.PostAsJsonAsync($"/api/invoices/{nch.Id}/status",new TransitionRequest(RequestStatus.Approved,nch.Version))).StatusCode);
    }
    [Fact] public async Task ArchiveIsSoftAndCopyHasIndependentIdentity()
    {
        using var factory = new ApiFactory(); using var client = factory.CreateClient(); var created = await Create(client);
        var copied = (await (await client.PostAsJsonAsync($"/api/invoices/{created.Id}/copy", new { })).Content.ReadFromJsonAsync<InvoiceDto>())!;
        Assert.NotEqual(created.Id, copied.Id); Assert.Equal(1, copied.Version);
        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsJsonAsync($"/api/invoices/{created.Id}/archive", new VersionRequest(1))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/invoices/{created.Id}")).StatusCode);
        using var scope = factory.Services.CreateScope();
        var stored = await scope.ServiceProvider.GetRequiredService<BillingDbContext>().Invoices.Include(x => x.History).SingleAsync(x => x.Id == created.Id);
        Assert.True(stored.Archived); Assert.Equal(2, stored.History.Count);
    }
    [Fact] public async Task GenerationIsIdempotentAndPreventsTemplateArchive()
    {
        using var factory = new ApiFactory(); using var client = factory.CreateClient(); var template = await Create(client);
        var rule = new RuleInput { Name = "Havi szolgáltatás", TemplateInvoiceId = template.Id, StartDate = new(2026, 9, 1), InvoiceDay = 30, CreateDaysBefore = 14 };
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync("/api/rules", new SaveRule(rule, 0))).StatusCode);
        var first = (await (await client.PostAsJsonAsync("/api/rules/generate", new GenerateRequest(new(2026, 9, 23)))).Content.ReadFromJsonAsync<GenerationResult>())!;
        var second = (await (await client.PostAsJsonAsync("/api/rules/generate", new GenerateRequest(new(2026, 9, 23)))).Content.ReadFromJsonAsync<GenerationResult>())!;
        Assert.Equal(1, first.Created); Assert.Equal(0, second.Created);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync($"/api/invoices/{template.Id}/archive", new VersionRequest(1))).StatusCode);
    }
    [Fact] public async Task ReportsUseCompletionOrPeriodDateAndHaveNoImplicitOneYearLimit()
    {
        using var factory = new ApiFactory(); using var client = factory.CreateClient();
        var completed = await Create(client, "Completed in 2028");
        var periodic = await Create(client, "Periodic in 2027");
        await Create(client, "Uncompleted");
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<BillingDbContext>();
            var a = await db.Invoices.SingleAsync(x => x.Id == completed.Id);
            a.Status = RequestStatus.Completed;
            a.History.Add(new() { Action = "LedgerImported", At = new DateTimeOffset(2028, 1, 1, 12, 0, 0, TimeSpan.Zero) });
            var b = await db.Invoices.SingleAsync(x => x.Id == periodic.Id);
            b.Status = RequestStatus.Completed; b.Data.PeriodicSettlement = true; b.Data.PeriodStart = new(2027, 5, 1); b.Data.PeriodEnd = new(2027, 5, 31);
            b.History.Add(new() { Action = "LedgerImported", At = new DateTimeOffset(2028, 1, 1, 12, 0, 0, TimeSpan.Zero) });
            await db.SaveChangesAsync();
        }
        var openEnded = (await client.GetFromJsonAsync<List<InvoiceSummary>>("/api/reports?from=2026-01-01"))!;
        Assert.Equal(2, openEnded.Count);
        Assert.Equal(periodic.Id, Assert.Single((await client.GetFromJsonAsync<List<InvoiceSummary>>("/api/reports?from=2027-05-01&to=2027-05-31"))!).Id);
        Assert.Equal(completed.Id, Assert.Single((await client.GetFromJsonAsync<List<InvoiceSummary>>("/api/reports?from=2028-01-01&to=2028-01-01"))!).Id);
        Assert.Empty((await client.GetFromJsonAsync<List<InvoiceSummary>>("/api/reports?from=2026-09-01&to=2026-09-30"))!);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync("/api/reports?from=2028-01-01&to=2027-01-01")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/reports.xlsx?from=2026-01-01")).StatusCode);
    }
    [Fact] public async Task RejectsForeignBrowserOrigin()
    {
        using var factory = new ApiFactory(); using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("Origin", "https://untrusted.example");
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/invoices")).StatusCode);
    }
    [Fact] public async Task FormListUsesLegacyPeriodDatesForDisplayFilterAndSort()
    {
        using var factory=new ApiFactory();using var client=factory.CreateClient();
        var adhoc=DomainTests.Input("Period ad-hoc");adhoc.InvoiceDate=new(2026,1,15);adhoc.PerformanceDate=new(2026,1,15);
        var same=DomainTests.Input("Period one month");same.PeriodicSettlement=true;same.PeriodStart=new(2026,2,1);same.PeriodEnd=new(2026,2,28);
        var range=DomainTests.Input("Period range");range.PeriodicSettlement=true;range.PeriodStart=new(2026,3,1);range.PeriodEnd=new(2026,5,31);
        foreach(var input in new[]{adhoc,same,range})(await client.PostAsJsonAsync("/api/invoices",input)).EnsureSuccessStatusCode();
        var list=(await client.GetFromJsonAsync<PagedResult<InvoiceSummary>>("/api/invoices?page=1&pageSize=50&sortColumn=4&descending=false"))!;
        Assert.Equal(["2026-01-15","2026-02","2026-03 - 2026-05"],list.Items.Select(x=>x.Period).ToArray());
        var filtered=(await client.GetFromJsonAsync<PagedResult<InvoiceSummary>>("/api/invoices?page=1&pageSize=50&period=2026-03%20-%202026-05"))!;
        Assert.Equal("Period range",Assert.Single(filtered.Items).Name);
    }
    [Fact] public async Task NullNestedPayloadIsValidationErrorRatherThanServerError()
    {
        using var factory = new ApiFactory(); using var client = factory.CreateClient(); var created = await Create(client);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PutAsJsonAsync($"/api/invoices/{created.Id}", new { input = (object?)null, version = 1 })).StatusCode);
        var input = DomainTests.Input("Null line"); input.Lines = [null!];
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/invoices", input)).StatusCode);
    }
    [Fact] public async Task DatabaseContainsNoViewsOrTriggers()
    {
        using var factory = new ApiFactory(); using var client = factory.CreateClient(); await client.GetAsync("/health");
        using var scope = factory.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<BillingDbContext>();
        using var command = db.Database.GetDbConnection().CreateCommand();
        command.CommandText = "SELECT count(*) FROM sqlite_master WHERE type IN ('view','trigger')";
        Assert.Equal(0L, await command.ExecuteScalarAsync());
    }
}
