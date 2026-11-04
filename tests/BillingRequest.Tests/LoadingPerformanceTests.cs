using System.Net.Http.Json;
using BillingRequest.Contracts;

namespace BillingRequest.Tests;

public sealed class LoadingPerformanceTests
{
    [Fact]
    public async Task InvoiceListPagesFiltersAndSortsOnServer()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        foreach (var name in new[] { "Perf Delta", "Perf Alpha", "Perf Echo", "Perf Bravo", "Perf Charlie" })
            (await client.PostAsJsonAsync("/api/invoices", DomainTests.Input(name))).EnsureSuccessStatusCode();

        var first = (await client.GetFromJsonAsync<PagedResult<InvoiceSummary>>("/api/invoices?page=1&pageSize=2&sortColumn=2&descending=false"))!;
        var second = (await client.GetFromJsonAsync<PagedResult<InvoiceSummary>>("/api/invoices?page=2&pageSize=2&sortColumn=2&descending=false"))!;
        Assert.Equal(5, first.Total);
        Assert.Equal(2, first.Items.Count);
        Assert.Equal(["Perf Alpha", "Perf Bravo"], first.Items.Select(x => x.Name));
        Assert.Equal(["Perf Charlie", "Perf Delta"], second.Items.Select(x => x.Name));

        var filtered = (await client.GetFromJsonAsync<PagedResult<InvoiceSummary>>("/api/invoices?name=Echo&page=1&pageSize=50"))!;
        Assert.Equal(1, filtered.Total);
        Assert.Equal("Perf Echo", Assert.Single(filtered.Items).Name);
    }

    [Fact]
    public async Task MasterDataLookupHonorsSmallResultLimit()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        for (var i = 0; i < 40; i++)
        {
            var input = new MasterDataInput { Kind = MasterDataKind.Job, Company = "HU_PS", Code = $"PERF-{i:D2}", Name = $"Performance job {i:D2}" };
            (await client.PostAsJsonAsync("/api/master-data", new SaveMasterData(input, 0))).EnsureSuccessStatusCode();
        }

        var limited = (await client.GetFromJsonAsync<List<MasterDataDto>>("/api/master-data?kind=Job&company=HU_PS&search=Performance&limit=30"))!;
        Assert.Equal(30, limited.Count);
        var exact = (await client.GetFromJsonAsync<List<MasterDataDto>>("/api/master-data?kind=Job&company=HU_PS&search=PERF-39&limit=30"))!;
        Assert.Equal("PERF-39", Assert.Single(exact).Input.Code);
    }
}
