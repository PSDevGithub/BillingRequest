using System.Net;
using System.Net.Http.Json;
using BillingRequest.Contracts;
using BillingRequest.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace BillingRequest.Tests;

public sealed class LegacyArchivedRuleTemplateTests
{
    [Fact]
    public async Task ActiveLegacyRuleCanResolveItsArchivedTemplateWithoutExposingTheInvoice()
    {
        using var factory = new ApiFactory(UserRole.Administrator);
        using var client = factory.CreateClient();
        var template = (await (await client.PostAsJsonAsync("/api/invoices", DomainTests.Input("Archived legacy template"))).Content.ReadFromJsonAsync<InvoiceDto>())!;
        var today = DateOnly.FromDateTime(DateTime.Today);
        var rule = (await (await client.PostAsJsonAsync("/api/rules", new SaveRule(new RuleInput
        {
            Name = "Legacy rule with archived template", TemplateInvoiceId = template.Id, StartDate = today,
            InvoiceDay = today.Day, CreateDaysBefore = 0
        }, 0))).Content.ReadFromJsonAsync<RuleDto>())!;

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<BillingDbContext>();
            var invoice = await db.Invoices.SingleAsync(x => x.Id == template.Id);
            invoice.Archived = true;
            await db.SaveChangesAsync();
        }

        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/invoices/{template.Id}")).StatusCode);
        var rules = (await client.GetFromJsonAsync<List<RuleDto>>("/api/rules"))!;
        Assert.Equal(template.Input.CustomerName, Assert.Single(rules, x => x.Id == rule.Id).Input.Invoice!.CustomerName);
        var resolved = (await client.GetFromJsonAsync<InvoiceDto>($"/api/rule-templates/{template.Id}"))!;
        Assert.Equal(template.Id, resolved.Id);
        var generated = (await (await client.PostAsJsonAsync("/api/rules/generate", new GenerateRequest(today))).Content.ReadFromJsonAsync<GenerationResult>())!;
        Assert.Contains(generated.InvoiceIds, id => id != 0);
    }
}
