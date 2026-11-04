using System.Net;
using System.Net.Http.Json;
using System.Text;
using BillingRequest.Contracts;
using BillingRequest.Domain;
using BillingRequest.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace BillingRequest.Tests;

public sealed class Br05WorkflowTests
{
    [Fact]
    public async Task PresaveAttachmentSurvivesValidationFailureAndIsClaimedAtomically()
    {
        using var factory = new ApiFactory(); using var client = factory.CreateClient();
        var setId = Guid.NewGuid(); var content = Encoding.UTF8.GetBytes("BR05 draft attachment");
        using var body = new ByteArrayContent(content); body.Headers.ContentType = new("text/plain");
        var stagedResponse = await client.PostAsync($"/api/attachment-drafts?setId={setId}&name=evidence.txt", body);
        stagedResponse.EnsureSuccessStatusCode();
        var staged = (await stagedResponse.Content.ReadFromJsonAsync<AttachmentDraftDto>())!;
        Assert.Equal(setId, staged.SetId); Assert.True(staged.ExpiresAt > DateTimeOffset.UtcNow);

        var invalid = DomainTests.Input("BR05 invalid draft save"); invalid.Lines[0].Quantity = 0;
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsJsonAsync("/api/invoices/with-attachments", new CreateInvoiceRequest(invalid, [staged.Id]))).StatusCode);
        Assert.Single((await client.GetFromJsonAsync<List<AttachmentDraftDto>>($"/api/attachment-drafts?setId={setId}"))!);

        var valid = DomainTests.Input("BR05 draft save");
        var create = await client.PostAsJsonAsync("/api/invoices/with-attachments", new CreateInvoiceRequest(valid, [staged.Id]));
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        var invoice = (await create.Content.ReadFromJsonAsync<InvoiceDto>())!;
        var attachments = (await client.GetFromJsonAsync<List<AttachmentDto>>($"/api/invoices/{invoice.Id}/attachments"))!;
        var attached = Assert.Single(attachments);
        Assert.Equal("evidence.txt", attached.FileName); Assert.Equal(content, await client.GetByteArrayAsync($"/api/attachments/{attached.Id}"));
        Assert.Empty((await client.GetFromJsonAsync<List<AttachmentDraftDto>>($"/api/attachment-drafts?setId={setId}"))!);
    }

    [Fact]
    public async Task DraftOwnershipExpiryAndDeletionAreEnforced()
    {
        using var factory = new ApiFactory(); using var client = factory.CreateClient(); var setId = Guid.NewGuid();
        Guid foreignId; Guid expiredId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<BillingDbContext>();
            var now = DateTimeOffset.UtcNow;
            var foreign = new AttachmentDraft { SetId = setId, Owner = "another-user", FileName = "foreign.txt", Content = [1], Length = 1, Sha256 = "X", CreatedAt = now, ExpiresAt = now.AddHours(1) };
            var expired = new AttachmentDraft { SetId = setId, Owner = "local-developer", FileName = "expired.txt", Content = [2], Length = 1, Sha256 = "Y", CreatedAt = now.AddDays(-2), ExpiresAt = now.AddDays(-1) };
            foreignId = foreign.Id; expiredId = expired.Id; db.AttachmentDrafts.AddRange(foreign, expired); await db.SaveChangesAsync();
        }

        Assert.Equal(HttpStatusCode.NotFound, (await client.DeleteAsync($"/api/attachment-drafts/{foreignId}")).StatusCode);
        Assert.Empty((await client.GetFromJsonAsync<List<AttachmentDraftDto>>($"/api/attachment-drafts?setId={setId}"))!);
        using var verification = factory.Services.CreateScope(); var verifyDb = verification.ServiceProvider.GetRequiredService<BillingDbContext>();
        Assert.False(await verifyDb.AttachmentDrafts.AnyAsync(x => x.Id == expiredId));
        Assert.True(await verifyDb.AttachmentDrafts.AnyAsync(x => x.Id == foreignId));
    }

    [Fact]
    public async Task SimilarWarningUsesLegacyCustomerAndPerformanceKeys()
    {
        using var factory = new ApiFactory(); using var client = factory.CreateClient();
        var originalInput = DomainTests.Input("BR05 original");
        var original = (await (await client.PostAsJsonAsync("/api/invoices", originalInput)).Content.ReadFromJsonAsync<InvoiceDto>())!;
        Assert.False((await (await client.PostAsJsonAsync($"/api/invoices/similar?except={original.Id}", originalInput)).Content.ReadFromJsonAsync<SimilarInvoiceResult>())!.Similar);

        var candidate = DomainTests.Input("BR05 candidate");
        Assert.True((await (await client.PostAsJsonAsync("/api/invoices/similar", candidate)).Content.ReadFromJsonAsync<SimilarInvoiceResult>())!.Similar);
        candidate.CustomerCode = "OTHER";
        Assert.False((await (await client.PostAsJsonAsync("/api/invoices/similar", candidate)).Content.ReadFromJsonAsync<SimilarInvoiceResult>())!.Similar);

        var periodic = DomainTests.Input("BR05 periodic"); periodic.PeriodicSettlement = true; periodic.PeriodStart = new(2026, 8, 1); periodic.PeriodEnd = new(2026, 8, 31);
        (await client.PostAsJsonAsync("/api/invoices", periodic)).EnsureSuccessStatusCode();
        periodic.Name = "BR05 periodic candidate"; periodic.InvoiceDate = periodic.InvoiceDate.AddDays(5);
        Assert.True((await (await client.PostAsJsonAsync("/api/invoices/similar", periodic)).Content.ReadFromJsonAsync<SimilarInvoiceResult>())!.Similar);
        periodic.PeriodEnd = new(2026, 9, 30);
        Assert.False((await (await client.PostAsJsonAsync("/api/invoices/similar", periodic)).Content.ReadFromJsonAsync<SimilarInvoiceResult>())!.Similar);
    }

    [Fact]
    public async Task NameUniquenessMatchesCustomerScopeAndIgnoresArchivedRows()
    {
        using var factory = new ApiFactory(); using var client = factory.CreateClient();
        var first = DomainTests.Input("Customer scoped name");
        var created = (await (await client.PostAsJsonAsync("/api/invoices", first)).Content.ReadFromJsonAsync<InvoiceDto>())!;
        var otherCustomer = DomainTests.Input("customer SCOPED name"); otherCustomer.CustomerCode = "TEST-002";
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync("/api/invoices", otherCustomer)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync("/api/invoices", DomainTests.Input(" CUSTOMER SCOPED NAME "))).StatusCode);
        (await client.PostAsJsonAsync($"/api/invoices/{created.Id}/archive", new VersionRequest(created.Version))).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync("/api/invoices", DomainTests.Input("Customer scoped name"))).StatusCode);
    }

    [Fact]
    public async Task InvalidDraftSelectionDoesNotCreateInvoiceOrConsumeValidDraft()
    {
        using var factory = new ApiFactory(); using var client = factory.CreateClient(); var setId = Guid.NewGuid();
        var stagedResponse = await client.PostAsync($"/api/attachment-drafts?setId={setId}&name=atomic.txt", new ByteArrayContent([1, 2, 3]));
        stagedResponse.EnsureSuccessStatusCode(); var staged = (await stagedResponse.Content.ReadFromJsonAsync<AttachmentDraftDto>())!;
        var input = DomainTests.Input("BR05 atomic draft selection");

        Assert.Equal(HttpStatusCode.Conflict,
            (await client.PostAsJsonAsync("/api/invoices/with-attachments", new CreateInvoiceRequest(input, [staged.Id, Guid.NewGuid()]))).StatusCode);
        Assert.Single((await client.GetFromJsonAsync<List<AttachmentDraftDto>>($"/api/attachment-drafts?setId={setId}"))!);
        var matches = await client.GetFromJsonAsync<PagedResult<InvoiceSummary>>("/api/invoices?search=BR05%20atomic%20draft%20selection");
        Assert.Equal(0, matches!.Total);
    }

    [Fact]
    public async Task DraftUploadEnforcesRoleTypeAndTwentyFileLimit()
    {
        using (var deniedFactory = new ApiFactory(UserRole.Finance))
        using (var deniedClient = deniedFactory.CreateClient())
            Assert.Equal(HttpStatusCode.Forbidden,
                (await deniedClient.PostAsync($"/api/attachment-drafts?setId={Guid.NewGuid()}&name=denied.txt", new ByteArrayContent([1]))).StatusCode);

        using var factory = new ApiFactory(); using var client = factory.CreateClient(); var setId = Guid.NewGuid();
        Assert.Equal(HttpStatusCode.BadRequest,
            (await client.PostAsync($"/api/attachment-drafts?setId={setId}&name=unsafe.exe", new ByteArrayContent([1]))).StatusCode);
        for (var index = 0; index < 20; index++)
            (await client.PostAsync($"/api/attachment-drafts?setId={setId}&name=file-{index}.txt", new ByteArrayContent([(byte)index]))).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.BadRequest,
            (await client.PostAsync($"/api/attachment-drafts?setId={setId}&name=overflow.txt", new ByteArrayContent([1]))).StatusCode);
    }
}
