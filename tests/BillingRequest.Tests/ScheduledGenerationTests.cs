using System.Net.Http.Json;
using BillingRequest.Contracts;
using BillingRequest.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace BillingRequest.Tests;

public sealed class ScheduledGenerationTests
{
    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    [Fact]
    public async Task WorkerUsesBusinessDateAndDedicatedActorAndCanRepeatAfterRestart()
    {
        using var factory = new ApiFactory(); using var client = factory.CreateClient();
        var template = (await (await client.PostAsJsonAsync("/api/invoices", DomainTests.Input("Worker template"))).Content.ReadFromJsonAsync<InvoiceDto>())!;
        var rule = new RuleInput { Name = "Scheduled rule", TemplateInvoiceId = template.Id, StartDate = new(2026, 9, 1), InvoiceDay = 24, CreateDaysBefore = 0 };
        (await client.PostAsJsonAsync("/api/rules", new SaveRule(rule, 0))).EnsureSuccessStatusCode();
        var broken = (await (await client.PostAsJsonAsync("/api/rules", new SaveRule(new RuleInput { Name = "Broken scheduled rule", TemplateInvoiceId = template.Id, StartDate = new(2026, 9, 1), InvoiceDay = 24, CreateDaysBefore = 0 }, 0))).Content.ReadFromJsonAsync<RuleDto>())!;
        using (var setup = factory.Services.CreateScope())
        {
            var brokenEntity = await setup.ServiceProvider.GetRequiredService<BillingDbContext>().Rules.Include(x => x.Jobs).SingleAsync(x => x.Id == broken.Id);
            Assert.NotEmpty(brokenEntity.Jobs); brokenEntity.Jobs.First().JobNumber = "NO-MATCHING-LINE";
            await setup.ServiceProvider.GetRequiredService<BillingDbContext>().SaveChangesAsync();
        }
        var clock = new FixedClock(new(2026, 9, 23, 22, 30, 0, TimeSpan.Zero)); // Already September 24 in Budapest.
        int generated;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<BillingDbContext>();
            var result = await new ScheduledGenerationJob(db, clock).Run(TimeZoneInfo.FindSystemTimeZoneById("Europe/Budapest"), default);
            Assert.Equal(1, result.Created); generated = Assert.Single(result.InvoiceIds);
            Assert.Single(result.Errors); Assert.Contains("Broken scheduled rule", result.Errors[0]);
        }
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<BillingDbContext>();
            var invoice = await db.Invoices.Include(x => x.History).SingleAsync(x => x.Id == generated);
            Assert.Equal(new DateOnly(2026, 9, 24), invoice.InvoiceDate);
            Assert.Equal(ScheduledGenerationJob.Actor, invoice.CreatedBy);
            Assert.Equal(ScheduledGenerationJob.Actor, Assert.Single(invoice.History).Actor);
            invoice.GenerationKey = "legacy:import:157147";
            invoice.Name = "Legacy generated name with a different displayed period";
            await db.SaveChangesAsync(); // Legacy imports use their import key and legacy name, but retain rule + invoice date.
            var repeated = await new ScheduledGenerationJob(db, clock).Run(TimeZoneInfo.FindSystemTimeZoneById("Europe/Budapest"), default);
            Assert.Equal(0, repeated.Created); Assert.DoesNotContain(repeated.Errors, x => x.Contains("Scheduled rule", StringComparison.Ordinal) && !x.Contains("Broken", StringComparison.Ordinal));
        }
    }

    [Fact]
    public async Task ForeignLiveLeasePreventsConcurrentGenerationAndExpiredLeaseRecovers()
    {
        using var factory = new ApiFactory(); using var client = factory.CreateClient();
        var template = (await (await client.PostAsJsonAsync("/api/invoices", DomainTests.Input("Leased template"))).Content.ReadFromJsonAsync<InvoiceDto>())!;
        (await client.PostAsJsonAsync("/api/rules", new SaveRule(new RuleInput { Name = "Leased rule", TemplateInvoiceId = template.Id, StartDate = new(2026, 9, 1), InvoiceDay = 25 }, 0))).EnsureSuccessStatusCode();
        var clock = new FixedClock(new(2026, 9, 25, 8, 0, 0, TimeSpan.Zero));
        using var scope = factory.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<BillingDbContext>();
        var lease = await db.BackgroundLeases.SingleAsync(x => x.Name == "generation"); lease.Owner = "other-instance"; lease.LeaseUntil = clock.GetUtcNow().AddMinutes(1); await db.SaveChangesAsync();
        Assert.Equal(0, (await new ScheduledGenerationJob(db, clock).Run(TimeZoneInfo.FindSystemTimeZoneById("Europe/Budapest"), default)).Created);
        lease.LeaseUntil = clock.GetUtcNow().AddSeconds(-1); await db.SaveChangesAsync();
        Assert.Equal(1, (await new ScheduledGenerationJob(db, clock).Run(TimeZoneInfo.FindSystemTimeZoneById("Europe/Budapest"), default)).Created);
    }
}
