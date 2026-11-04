using System.Net;
using System.Net.Http.Json;
using BillingRequest.Contracts;
using BillingRequest.Infrastructure;
using Microsoft.Extensions.Options;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace BillingRequest.Tests;

public sealed class Br08ReferenceSyncTests
{
    private static ReferenceDataSnapshot Snapshot(IReadOnlyList<ReferenceMasterRow> rows, IReadOnlyList<ReferenceSyncScope>? scopes = null, IReadOnlyList<ReferenceRateRow>? rates = null)
        => new("test-source", DateTimeOffset.UtcNow, scopes ?? [new(MasterDataKind.Customer, "HU_PS"), new(MasterDataKind.Job, "HU_PS")], rows, rates ?? [new("HU_PS", "EUR", new(2026, 9, 1), 400)]);

    [Fact] public async Task RepeatedSyncUpdatesInactivatesAndDoesNotRewriteHistoricalInvoice()
    {
        var initial = Snapshot([
            new(new() { Kind = MasterDataKind.Customer, Company = "HU_PS", Code = "C1", Name = "Original customer" }),
            new(new() { Kind = MasterDataKind.Job, Company = "HU_PS", Code = "J1", Name = "Original job", JobCategory = "Non Chargeable", ManagerId = "m1", ManagerName = "Manager" })]);
        using var factory = new ApiFactory(referenceSnapshot: initial); using var client = factory.CreateClient();
        var first = await (await client.PostAsync("/api/reference-sync", null)).Content.ReadFromJsonAsync<ReferenceSyncDetails>();
        Assert.NotNull(first); Assert.Equal("Succeeded", first.Run.Status); Assert.Equal(3, first.Run.Inserted);
        var invoiceInput = DomainTests.Input("Historical master snapshot"); invoiceInput.CustomerCode = "C1"; invoiceInput.CustomerName = "Original customer";
        var invoice = await (await client.PostAsJsonAsync("/api/invoices", invoiceInput)).Content.ReadFromJsonAsync<InvoiceDto>();

        factory.SetReferenceSnapshot(Snapshot([new(new() { Kind = MasterDataKind.Customer, Company = "HU_PS", Code = "C1", Name = "Changed customer" })]));
        var second = await (await client.PostAsync("/api/reference-sync", null)).Content.ReadFromJsonAsync<ReferenceSyncDetails>();
        Assert.NotNull(second); Assert.Equal(1, second.Run.Updated); Assert.Equal(1, second.Run.Inactivated); Assert.Equal(1, second.Run.Unchanged);
        var master = (await client.GetFromJsonAsync<List<MasterDataDto>>("/api/master-data?company=HU_PS&includeInactive=true"))!;
        Assert.Equal("Changed customer", master.Single(x => x.Input.Kind == MasterDataKind.Customer).Input.Name);
        var inactiveJob = master.Single(x => x.Input.Kind == MasterDataKind.Job); Assert.False(inactiveJob.Input.Active); Assert.Equal("Non Chargeable", inactiveJob.Input.JobCategory);
        Assert.DoesNotContain((await client.GetFromJsonAsync<List<MasterDataDto>>("/api/master-data?kind=Job&company=HU_PS"))!, x => x.Input.Code == "J1");
        Assert.Equal(HttpStatusCode.Conflict, (await client.PutAsJsonAsync($"/api/master-data/{inactiveJob.Id}", new SaveMasterData(inactiveJob.Input, inactiveJob.Version))).StatusCode);
        Assert.Equal("Original customer", (await client.GetFromJsonAsync<InvoiceDto>($"/api/invoices/{invoice!.Id}"))!.Input.CustomerName);

        var repeated = await (await client.PostAsync("/api/reference-sync", null)).Content.ReadFromJsonAsync<ReferenceSyncDetails>();
        Assert.NotNull(repeated); Assert.Equal(0, repeated.Run.Inserted); Assert.Equal(0, repeated.Run.Updated); Assert.Equal(0, repeated.Run.Inactivated); Assert.Equal(2, repeated.Run.Unchanged);
    }

    [Fact] public async Task InvalidRowsAreQuarantinedAndProtectTheirScopeFromInactivation()
    {
        var existing = Snapshot([new(new() { Kind = MasterDataKind.Customer, Company = "HU_PS", Code = "C1", Name = "Keep me" })], [new(MasterDataKind.Customer, "HU_PS")], []);
        using var factory = new ApiFactory(referenceSnapshot: existing); using var client = factory.CreateClient();
        (await client.PostAsync("/api/reference-sync", null)).EnsureSuccessStatusCode();
        factory.SetReferenceSnapshot(Snapshot([new(new() { Kind = MasterDataKind.Customer, Company = "HU_PS", Code = "", Name = "Invalid" })], [new(MasterDataKind.Customer, "HU_PS")], []));
        var result = await (await client.PostAsync("/api/reference-sync", null)).Content.ReadFromJsonAsync<ReferenceSyncDetails>();
        Assert.NotNull(result); Assert.Equal("PartiallySucceeded", result.Run.Status); Assert.Equal(1, result.Run.Errors); Assert.Single(result.Errors);
        Assert.True((await client.GetFromJsonAsync<List<MasterDataDto>>("/api/master-data?kind=Customer&company=HU_PS"))!.Single().Input.Active);
    }

    [Fact] public async Task ConflictingHistoricalRateIsReportedAndOriginalRateRemains()
    {
        using var factory = new ApiFactory(referenceSnapshot: Snapshot([], [], [new("HU_PS", "EUR", new(2026, 9, 1), 400)])); using var client = factory.CreateClient();
        (await client.PostAsync("/api/reference-sync", null)).EnsureSuccessStatusCode();
        factory.SetReferenceSnapshot(Snapshot([], [], [new("HU_PS", "EUR", new(2026, 9, 1), 410)]));
        var conflict = await (await client.PostAsync("/api/reference-sync", null)).Content.ReadFromJsonAsync<ReferenceSyncDetails>();
        Assert.NotNull(conflict); Assert.Equal("PartiallySucceeded", conflict.Run.Status); Assert.Equal(1, conflict.Run.Errors);
        Assert.Equal(400, (await client.GetFromJsonAsync<CurrencyQuote>("/api/exchange-rates/quote?company=HU_PS&from=EUR&to=HUF&asOf=2026-09-02"))!.Rate);
    }

    [Fact] public async Task OnlyAdministratorCanTriggerOrReadSyncRuns()
    {
        var snapshot = Snapshot([], [], []);
        using var factory = new ApiFactory(UserRole.Finance, referenceSnapshot: snapshot); using var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsync("/api/reference-sync", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/reference-sync")).StatusCode);
    }

    [Fact] public async Task SourceOutageIsVisibleAndARecoveredRetrySucceeds()
    {
        var snapshot = Snapshot([], [], []);
        using var factory = new ApiFactory(referenceSnapshot: snapshot); using var client = factory.CreateClient();
        factory.SetReferenceFailure(new IOException("Test source unavailable"));
        var failed = await (await client.PostAsync("/api/reference-sync", null)).Content.ReadFromJsonAsync<ReferenceSyncDetails>();
        Assert.NotNull(failed); Assert.Equal("Failed", failed.Run.Status); Assert.Single(failed.Errors);
        factory.SetReferenceSnapshot(snapshot);
        var recovered = await (await client.PostAsync("/api/reference-sync", null)).Content.ReadFromJsonAsync<ReferenceSyncDetails>();
        Assert.NotNull(recovered); Assert.Equal("Succeeded", recovered.Run.Status);
        var runs = await client.GetFromJsonAsync<List<ReferenceSyncRunDto>>("/api/reference-sync");
        Assert.Equal(["Succeeded", "Failed"], runs!.Take(2).Select(x => x.Status).ToArray());
    }

    [Fact] public async Task JsonAdapterReadsConfiguredSnapshotWithoutGuessingValues()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "br08-" + Guid.NewGuid().ToString("N") + ".json");
        var expected = Snapshot([new(new() { Kind = MasterDataKind.Resource, Company = "HU_PS", Code = "17", Name = "Consulting", VatPostingGroup = "SERV" })], [new(MasterDataKind.Resource, "HU_PS")], []);
        try
        {
            var json = new JsonSerializerOptions(); json.Converters.Add(new JsonStringEnumConverter());
            await File.WriteAllTextAsync(path, JsonSerializer.Serialize(expected, json));
            var actual = await new JsonReferenceDataSource(Options.Create(new ReferenceDataSourceOptions { SnapshotPath = path })).Fetch(default);
            Assert.Equal("SERV", Assert.Single(actual.MasterData).Input.VatPostingGroup);
        }
        finally { if (File.Exists(path)) File.Delete(path); }
    }

    [Fact] public async Task BusinessCentralAdapterRejectsAnyUnapprovedSourceBeforeReadingCredentials()
    {
        var options = Options.Create(new ReferenceDataSourceOptions { Provider = "BusinessCentralSynapse", Server = "other.example", Database = "BCSync", CredentialPath = "missing" });
        var source = new BusinessCentralReferenceDataSource(new HttpClient(), options);
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => source.Fetch(default));
        Assert.Contains("nincs engedélyezve", error.Message);
    }
}
