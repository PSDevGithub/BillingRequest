extern alias ClientApp;

using System.Net.Http.Json;
using BillingRequest.Contracts;
using BillingRequest.Domain;
using BillingRequest.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Text.Json;
using Presentation = ClientApp::BillingRequest.Client.Services.LegacyDispatchPresentation;

namespace BillingRequest.Tests;

public sealed class Br11UiParityTests
{
    [Fact]
    public async Task ForecastAcceptanceIsPersistedWithInvoiceAndRuleBlueprint()
    {
        using var factory = new ApiFactory(); using var client = factory.CreateClient();
        var input = DomainTests.Input("BR11 forecast acceptance"); input.ForecastAccepted = true;
        var invoice = (await (await client.PostAsJsonAsync("/api/invoices", input)).Content.ReadFromJsonAsync<InvoiceDto>())!;
        Assert.True((await client.GetFromJsonAsync<InvoiceDto>($"/api/invoices/{invoice.Id}"))!.Input.ForecastAccepted);
        var rule = (await (await client.PostAsJsonAsync("/api/rules", new SaveRule(new RuleInput { Name = "BR11 forecast rule", Invoice = input, StartDate = DateOnly.FromDateTime(DateTime.Today) }, 0))).Content.ReadFromJsonAsync<RuleDto>())!;
        Assert.True(rule.Input.Invoice!.ForecastAccepted);
    }

    [Fact]
    public async Task CentralEmailSwitchIsPersistedAndPreventsQueueingWhenDisabled()
    {
        using var factory = new ApiFactory(UserRole.Administrator); using var client = factory.CreateClient();
        var input = DomainTests.Input("BR11 central email disabled");
        input.SendEmailCentrally = false;
        input.RecipientEmail = "recipient@example.invalid";
        var created = (await (await client.PostAsJsonAsync("/api/invoices", input)).Content.ReadFromJsonAsync<InvoiceDto>())!;
        Assert.False(created.Input.SendEmailCentrally);
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<BillingDbContext>();
            var entity = await db.Invoices.SingleAsync(x => x.Id == created.Id);
            entity.Status = RequestStatus.Completed;
            entity.DocumentNumber = "DOC-CENTRAL-OFF";
            await db.SaveChangesAsync();
        }
        var loaded = (await client.GetFromJsonAsync<InvoiceDto>($"/api/invoices/{created.Id}"))!;
        Assert.False(loaded.Input.SendEmailCentrally);
        Assert.Equal(System.Net.HttpStatusCode.Conflict,
            (await client.PostAsJsonAsync("/api/dispatch", new DispatchRequest(loaded.Id, loaded.Version))).StatusCode);
    }

    [Fact]
    public async Task BillingDetailsPreservesLegacyPaymentCodeAndFixedDueDate()
    {
        using var factory = new ApiFactory(); using var client = factory.CreateClient();
        var input = DomainTests.Input("Legacy billing details");
        input.PaymentTermCode = "8DAY"; input.PaymentDays = 8; input.FixedDueDate = new(2026, 10, 5);
        var created = (await (await client.PostAsJsonAsync("/api/invoices", input)).Content.ReadFromJsonAsync<InvoiceDto>())!;
        var loaded = (await client.GetFromJsonAsync<InvoiceDto>($"/api/invoices/{created.Id}"))!;
        Assert.Equal("8DAY", loaded.Input.PaymentTermCode);
        Assert.Equal(new DateOnly(2026, 10, 5), loaded.Input.FixedDueDate);
        Assert.Equal(new DateOnly(2026, 10, 5), loaded.Totals.DueDate);
    }

    [Fact]
    public async Task NotInvoicedToggleDoesNotRecalculateLegacySnapshot()
    {
        using var factory = new ApiFactory(UserRole.Administrator);
        using var client = factory.CreateClient();
        var input = DomainTests.Input("Legacy incomplete period");
        input.PeriodicSettlement = true;
        input.PeriodStart = new(2026, 9, 1);
        input.PeriodEnd = new(2026, 9, 30);
        var created = (await (await client.PostAsJsonAsync("/api/invoices", input)).Content.ReadFromJsonAsync<InvoiceDto>())!;
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<BillingDbContext>();
            var entity = await db.Invoices.SingleAsync(x => x.Id == created.Id);
            entity.Data.PeriodStart = null; // Legacy snapshots can contain this historical inconsistency.
            await db.SaveChangesAsync();
        }
        var legacy = (await client.GetFromJsonAsync<InvoiceDto>($"/api/invoices/{created.Id}"))!;
        var changed = (await (await client.PostAsJsonAsync($"/api/invoices/{created.Id}/status", new TransitionRequest(RequestStatus.NotInvoiced, legacy.Version, Input: legacy.Input))).Content.ReadFromJsonAsync<InvoiceDto>())!;
        Assert.Equal(RequestStatus.NotInvoiced, changed.Status);
        Assert.Equal(created.Totals.DueDate, changed.Totals.DueDate);
        Assert.Equal(created.Totals.PerformanceDate, changed.Totals.PerformanceDate);
        Assert.Equal(created.Totals.Net, changed.Totals.Net);
        Assert.Equal(created.Totals.AdminNet, changed.Totals.AdminNet);
        Assert.Equal(created.Totals.Vat, changed.Totals.Vat);
        Assert.Equal(created.Totals.Gross, changed.Totals.Gross);
        Assert.Equal(created.Totals.Lines, changed.Totals.Lines);

        var edited = JsonSerializer.Deserialize<InvoiceInput>(JsonSerializer.Serialize(changed.Input))!;
        edited.Name += " edited";
        Assert.Equal(System.Net.HttpStatusCode.Conflict, (await client.PostAsJsonAsync($"/api/invoices/{created.Id}/status", new TransitionRequest(RequestStatus.Created, changed.Version, Input: edited))).StatusCode);
        var restored = (await (await client.PostAsJsonAsync($"/api/invoices/{created.Id}/status", new TransitionRequest(RequestStatus.Created, changed.Version))).Content.ReadFromJsonAsync<InvoiceDto>())!;
        Assert.Equal(RequestStatus.Created, restored.Status);
    }

    [Fact]
    public async Task GeneratedInvoiceCarriesCreatorAndParentRuleAndSupportsLegacyNotInvoicedStatus()
    {
        using var factory = new ApiFactory(UserRole.Administrator, "847");
        using var client = factory.CreateClient();
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<BillingDbContext>();
            db.UserProfiles.Add(new UserProfile { Subject = "847", DisplayName = "Havasi Richárd", UserName = "havasir", Role = UserRole.Administrator, LastSyncedAt = DateTimeOffset.UtcNow });
            await db.SaveChangesAsync();
        }
        var template = (await (await client.PostAsJsonAsync("/api/invoices", DomainTests.Input("BR11 parent template"))).Content.ReadFromJsonAsync<InvoiceDto>())!;
        var today = DateOnly.FromDateTime(DateTime.Today);
        var ruleInput = new RuleInput { Name = "BR11 parent rule", TemplateInvoiceId = template.Id, StartDate = today, InvoiceDay = today.Day, CreateDaysBefore = 0 };
        var rule = (await (await client.PostAsJsonAsync("/api/rules", new SaveRule(ruleInput, 0))).Content.ReadFromJsonAsync<RuleDto>())!;
        var generated = (await (await client.PostAsJsonAsync("/api/rules/generate", new GenerateRequest(today))).Content.ReadFromJsonAsync<GenerationResult>())!;
        var invoice = (await client.GetFromJsonAsync<InvoiceDto>($"/api/invoices/{Assert.Single(generated.InvoiceIds)}"))!;

        Assert.Equal("Havasi Richárd", invoice.CreatedByName);
        Assert.Equal(rule.Number, invoice.ParentRuleNumber);
        Assert.Equal("BR11 parent rule", invoice.ParentRuleName);
        var changed = (await (await client.PostAsJsonAsync($"/api/invoices/{invoice.Id}/status", new TransitionRequest(RequestStatus.NotInvoiced, invoice.Version))).Content.ReadFromJsonAsync<InvoiceDto>())!;
        Assert.Equal(RequestStatus.NotInvoiced, changed.Status);
        Assert.True(InvoicePolicy.ValidRecipients("first@example.invalid, second@example.invalid"));
    }

    [Fact]
    public async Task InvoiceListCarriesLegacyPostListFieldsAndAttachmentCount()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var input = DomainTests.Input("BR11 post row");
        input.RecipientName = "Sample recipient";
        input.RecipientPerson = "Sample contact";
        input.PostalAddress = "Sample address 1";
        input.SendByPost = true;
        var created = (await (await client.PostAsJsonAsync("/api/invoices", input)).Content.ReadFromJsonAsync<InvoiceDto>())!;
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<BillingDbContext>();
            var invoice = await db.Invoices.SingleAsync(x => x.Id == created.Id);
            invoice.DocumentNumber = "DOC-11";
            db.Attachments.Add(new InvoiceAttachment { InvoiceId = created.Id, FileName = "sample.pdf", ContentType = "application/pdf", Content = "%PDF-1.7"u8.ToArray(), Length = 8, Sha256 = "00", SourceSystem = "BusinessCentral", ExternalOperationId = "document-11" });
            await db.SaveChangesAsync();
        }

        var page = (await client.GetFromJsonAsync<PagedResult<InvoiceSummary>>("/api/invoices?page=1&pageSize=100"))!;
        var row = Assert.Single(page.Items);
        Assert.Equal("Sample recipient", row.RecipientName);
        Assert.Equal("Sample contact", row.RecipientPerson);
        Assert.Equal("Sample address 1", row.PostalAddress);
        Assert.Equal(1, row.AttachmentCount);
        Assert.Equal("DOC-11", row.DocumentNumber);
        var document = await client.GetAsync($"/api/invoices/{row.Id}/document");
        document.EnsureSuccessStatusCode();
        Assert.Equal("application/pdf", document.Content.Headers.ContentType?.MediaType);
        Assert.Equal("sample.pdf", document.Content.Headers.ContentDisposition?.FileNameStar ?? document.Content.Headers.ContentDisposition?.FileName?.Trim('"'));
    }

    [Fact]
    public void DispatchPresentationMatchesLegacyEmailAndPostTables()
    {
        Assert.Equal(["ID", "Doc. No", "Form Name", "Customer Name", "Period", "Status"], Presentation.EmailColumns);
        Assert.Equal(["ID", "Doc. No", "Recipient", "Recipient Person", "Address", "NOA", "Post State"], Presentation.PostColumns);
        var id = 42;
        var invoice = new InvoiceSummary(id, "Form", "Customer", "HU_PS", new(2026, 9, 25), "HUF", RequestStatus.Completed, 0, 1, true, false,
            Number: 42, DocumentNumber: "DOC-42", Period: "2026-09", RecipientName: "Recipient", RecipientPerson: "Person", PostalAddress: "Address", AttachmentCount: 3);
        var sent = new DispatchDto(Guid.NewGuid(), id, "recipient@example.invalid", DispatchState.Sent, 1, null, DateTimeOffset.UtcNow);

        Assert.Equal("Recipient", Presentation.Value(invoice, 2, false, []));
        Assert.Equal("3", Presentation.Value(invoice, 5, false, []));
        Assert.Equal("Pending", Presentation.Value(invoice, 6, false, []));
        Assert.Equal("Sent", Presentation.Value(invoice, 5, true, [sent]));
        Assert.False(Presentation.IsSelectable(invoice, true, [sent]));
        Assert.True(Presentation.IsSelectable(invoice, false, []));
    }
}
