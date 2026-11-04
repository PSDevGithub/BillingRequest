using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using BillingRequest.Contracts;
using BillingRequest.Domain;
using BillingRequest.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace BillingRequest.Tests;

public sealed class Br07AuthorizationTests
{
    [Theory]
    [InlineData(UserRole.Administrator, true)]
    [InlineData(UserRole.Assistant, true)]
    [InlineData(UserRole.Manager, true)]
    [InlineData(UserRole.Senior, true)]
    [InlineData(UserRole.Finance, false)]
    [InlineData(UserRole.Dispatch, false)]
    public async Task InvoiceCreationUsesRoleAndEveryJobGrant(UserRole role, bool allowed)
    {
        var subject = "matrix-" + role;
        using var factory = new ApiFactory(role, subject); using var client = factory.CreateClient();
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<BillingDbContext>();
            db.JobAccess.Add(new JobAccess { Subject = subject, Company = "HU_PS", JobNumber = "TEST-JOB", CanEdit = true });
            await db.SaveChangesAsync();
        }
        var response = await client.PostAsJsonAsync("/api/invoices", DomainTests.Input("BR-07 role matrix"));
        Assert.Equal(allowed ? HttpStatusCode.Created : HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [InlineData(UserRole.Administrator, HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.OK)]
    [InlineData(UserRole.Assistant, HttpStatusCode.Forbidden, HttpStatusCode.Forbidden, HttpStatusCode.Forbidden)]
    [InlineData(UserRole.Manager, HttpStatusCode.Forbidden, HttpStatusCode.Forbidden, HttpStatusCode.Forbidden)]
    [InlineData(UserRole.Senior, HttpStatusCode.Forbidden, HttpStatusCode.Forbidden, HttpStatusCode.Forbidden)]
    [InlineData(UserRole.Finance, HttpStatusCode.Forbidden, HttpStatusCode.OK, HttpStatusCode.OK)]
    [InlineData(UserRole.Dispatch, HttpStatusCode.Forbidden, HttpStatusCode.Forbidden, HttpStatusCode.OK)]
    public async Task AdministrativeFinanceAndDispatchEndpointsFollowRoleMatrix(UserRole role, HttpStatusCode access, HttpStatusCode finance, HttpStatusCode dispatch)
    {
        using var factory = new ApiFactory(role); using var client = factory.CreateClient();
        Assert.Equal(access, (await client.GetAsync("/api/job-access")).StatusCode);
        Assert.Equal(finance, (await client.GetAsync("/api/exports")).StatusCode);
        Assert.Equal(dispatch, (await client.GetAsync("/api/dispatch")).StatusCode);
    }

    [Fact] public async Task ForeignCompanyInvoiceAndAttachmentCannotBeEnumeratedOrDownloaded()
    {
        const string subject = "company-scoped-manager";
        using var factory = new ApiFactory(UserRole.Manager, subject); using var client = factory.CreateClient();
        int invoiceId; Guid attachmentId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<BillingDbContext>();
            db.JobAccess.Add(new JobAccess { Subject = subject, Company = "HU_PS", JobNumber = "TEST-JOB", CanEdit = true });
            var input = DomainTests.Input("Foreign company"); input.Company = "HU_AAPS";
            var invoice = new Invoice { Id = 12345, Name = input.Name, CustomerName = input.CustomerName, Company = input.Company, Currency = input.Currency, InvoiceDate = input.InvoiceDate, CreatedBy = "other-user", GenerationKey = "br07-foreign", Data = input, Totals = InvoicePolicy.Calculate(input) };
            var content = new byte[] { 1, 2, 3 };
            var attachment = new InvoiceAttachment { InvoiceId = invoice.Id, FileName = "foreign.pdf", ContentType = "application/pdf", Content = content, Length = content.Length, Sha256 = Convert.ToHexString(SHA256.HashData(content)), UploadedBy = "other-user", UploadedAt = DateTimeOffset.UtcNow };
            db.Invoices.Add(invoice); db.Attachments.Add(attachment); await db.SaveChangesAsync();
            invoiceId = invoice.Id; attachmentId = attachment.Id;
        }
        var list = await client.GetFromJsonAsync<PagedResult<InvoiceSummary>>("/api/invoices");
        Assert.NotNull(list); Assert.Equal(0, list.Total);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/invoices/{invoiceId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/invoices/{invoiceId}/attachments")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/attachments/{attachmentId}")).StatusCode);
    }
}
