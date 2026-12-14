using System.Net;
using System.Net.Http.Json;
using BillingRequest.Contracts;
using BillingRequest.Domain;
using BillingRequest.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace BillingRequest.Tests;

public sealed class StornoWorkflowTests
{
    [Fact]
    public async Task CreatesLinkedStornoAndNewFormsAndSubmitsThemTogether()
    {
        using var factory = new ApiFactory(); using var client = factory.CreateClient();
        var original = await CreateCompleted(factory, client, "Original invoice");

        var response = await client.PostAsJsonAsync($"/api/invoices/{original.Id}/storno", new CreateStornoRequest(true));
        response.EnsureSuccessStatusCode();
        var created = (await response.Content.ReadFromJsonAsync<StornoCreationResult>())!;
        Assert.Equal(InvoiceFormType.Storno, created.Storno.FormType);
        Assert.Equal(InvoiceFormType.New, created.NewForm!.FormType);
        Assert.Equal(-original.Totals.Net, created.Storno.Totals.Net);
        Assert.Equal(original.Totals.Net, created.NewForm.Totals.Net);
        Assert.Equal("INV-2026-001", created.Storno.Storno!.OriginalInvoiceNumber);
        Assert.Equal(2, created.Storno.Storno.ConnectedForms.Count);

        var updated = (await (await client.PutAsJsonAsync($"/api/invoices/{created.Storno.Id}/storno",
            new UpdateStornoRequest(created.Storno.Version, true, "Customer requested correction"))).Content.ReadFromJsonAsync<InvoiceDto>())!;
        Assert.True(updated.Storno!.InvoiceReceivedByCustomer);
        Assert.Equal("Customer requested correction", updated.Storno.ReasonOfModification);

        var approvedNew = (await (await client.PostAsJsonAsync($"/api/invoices/{created.NewForm.Id}/status",
            new TransitionRequest(RequestStatus.Approved, created.NewForm.Version))).Content.ReadFromJsonAsync<InvoiceDto>())!;
        (await client.PostAsJsonAsync($"/api/invoices/{created.NewForm.Id}/status",
            new TransitionRequest(RequestStatus.Submitted, approvedNew.Version))).EnsureSuccessStatusCode();
        var storno = (await client.GetFromJsonAsync<InvoiceDto>($"/api/invoices/{created.Storno.Id}"))!;
        Assert.Equal(RequestStatus.Submitted, storno.Status);
    }

    [Fact]
    public async Task DeletingDraftStornoArchivesItsConnectedNewForm()
    {
        using var factory = new ApiFactory(); using var client = factory.CreateClient();
        var original = await CreateCompleted(factory, client, "Delete correction source");
        var created = (await (await client.PostAsJsonAsync($"/api/invoices/{original.Id}/storno", new CreateStornoRequest(true))).Content.ReadFromJsonAsync<StornoCreationResult>())!;
        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsJsonAsync($"/api/invoices/{created.Storno.Id}/archive", new VersionRequest(created.Storno.Version))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/invoices/{created.Storno.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/invoices/{created.NewForm!.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/api/invoices/{original.Id}")).StatusCode);
    }

    [Fact]
    public void StornoExportUsesCreditMemoAndOriginalDocumentNumber()
    {
        var input = DomainTests.Input();
        input.Lines[0].UnitPrice = -10000;
        var invoice = new Invoice { Id = 42, FormType = InvoiceFormType.Storno, OriginalInvoiceNumber = "INV/42", Data = input, Totals = InvoicePolicy.Calculate(input) };
        var rows = NavisionExportPolicy.Rows(invoice, 1);
        var row = rows.First();
        Assert.Equal("V-JÓV+", row[Array.IndexOf(NavisionExportPolicy.Columns, "No_Series")]);
        Assert.Equal(["10000", "1000"], rows.Select(x => x[Array.IndexOf(NavisionExportPolicy.Columns, "Unit_Price")]));
        Assert.Equal("3", row[Array.IndexOf(NavisionExportPolicy.Columns, "Document_Type")]);
        Assert.Equal("INV/42", row[Array.IndexOf(NavisionExportPolicy.Columns, "OriginalDocumentNo")]);
        Assert.Equal("", row[Array.IndexOf(NavisionExportPolicy.Columns, "PeriodicalSettlement")]);
    }

    private static async Task<InvoiceDto> CreateCompleted(ApiFactory factory, HttpClient client, string name)
    {
        var created = (await (await client.PostAsJsonAsync("/api/invoices", DomainTests.Input(name))).Content.ReadFromJsonAsync<InvoiceDto>())!;
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BillingDbContext>();
        var entity = await db.Invoices.SingleAsync(x => x.Id == created.Id);
        entity.Status = RequestStatus.Completed; entity.DocumentNumber = "INV-2026-001";
        await db.SaveChangesAsync();
        return (await client.GetFromJsonAsync<InvoiceDto>($"/api/invoices/{created.Id}"))!;
    }
}
