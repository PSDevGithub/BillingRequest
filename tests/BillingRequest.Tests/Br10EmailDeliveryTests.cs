using System.Net.Http.Json;
using BillingRequest.Contracts;
using BillingRequest.Domain;
using BillingRequest.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace BillingRequest.Tests;

public sealed class Br10EmailDeliveryTests
{
    private sealed class MutableClock(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = now;
        public override DateTimeOffset GetUtcNow() => Now;
    }
    private sealed class Sender(Func<EmailEnvelope, int, EmailSendResult> result) : IEmailSender
    {
        public int Calls { get; private set; }
        public List<EmailEnvelope> Envelopes { get; } = [];
        public Task<EmailSendResult> Send(EmailEnvelope envelope, CancellationToken ct)
        {
            Calls++; Envelopes.Add(envelope);
            return Task.FromResult(result(envelope, Calls));
        }
    }
    private static EmailDeliveryOptions Options() => new() { BatchSize = 10, LeaseSeconds = 60, MaxAttempts = 2, BaseRetrySeconds = 10 };

    [Fact]
    public async Task OneLeaseProducesOneSendAndStoresProviderId()
    {
        using var factory = new ApiFactory(); await factory.CreateClient().GetAsync("/health");
        var clock = new MutableClock(new(2026, 9, 25, 8, 0, 0, TimeSpan.Zero));
        var sender = new Sender((_, _) => new("provider-42"));
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<BillingDbContext>();
        await Seed(db, clock.Now);
        var service = new DispatchDeliveryService(db, sender, Options(), clock);
        Assert.Equal(1, await service.RunBatch("instance-a", default));
        Assert.Equal(0, await service.RunBatch("instance-b", default));
        var row = await db.DispatchMessages.AsNoTracking().SingleAsync();
        Assert.Equal(1, sender.Calls); Assert.Equal(DispatchState.Sent, row.State); Assert.Equal("provider-42", row.ProviderMessageId);
        Assert.Contains(await db.Set<AuditEntry>().ToListAsync(), x => x.Action == "EmailSent");
    }

    [Fact]
    public async Task DefiniteFailureBacksOffThenBecomesPoison()
    {
        using var factory = new ApiFactory(); await factory.CreateClient().GetAsync("/health");
        var clock = new MutableClock(new(2026, 9, 25, 8, 0, 0, TimeSpan.Zero));
        var sender = new Sender((_, _) => throw new EmailSendException("definite", false));
        await using var scope = factory.Services.CreateAsyncScope(); var db = scope.ServiceProvider.GetRequiredService<BillingDbContext>(); await Seed(db, clock.Now);
        var service = new DispatchDeliveryService(db, sender, Options(), clock);
        await service.RunBatch("a", default);
        var first = await db.DispatchMessages.AsNoTracking().SingleAsync();
        Assert.Equal(DispatchState.Pending, first.State); Assert.Equal(clock.Now.AddSeconds(10), first.NextAttemptAt);
        Assert.Equal(0, await service.RunBatch("b", default));
        clock.Now = clock.Now.AddSeconds(10); await service.RunBatch("b", default);
        var last = await db.DispatchMessages.AsNoTracking().SingleAsync();
        Assert.Equal(DispatchState.Failed, last.State); Assert.Equal(2, last.Attempts); Assert.Null(last.NextAttemptAt);
    }

    [Fact]
    public async Task TimeoutAndExpiredLeaseRequireReconciliationWithoutResend()
    {
        using var factory = new ApiFactory(); await factory.CreateClient().GetAsync("/health");
        var clock = new MutableClock(new(2026, 9, 25, 8, 0, 0, TimeSpan.Zero));
        var sender = new Sender((_, _) => throw new EmailSendException("timeout", true));
        await using var scope = factory.Services.CreateAsyncScope(); var db = scope.ServiceProvider.GetRequiredService<BillingDbContext>(); await Seed(db, clock.Now);
        var service = new DispatchDeliveryService(db, sender, Options(), clock);
        await service.RunBatch("a", default); await service.RunBatch("b", default);
        Assert.Equal(1, sender.Calls); Assert.Equal(DispatchState.Uncertain, (await db.DispatchMessages.AsNoTracking().SingleAsync()).State);

        db.ChangeTracker.Clear();
        var row = await db.DispatchMessages.SingleAsync(); row.State = DispatchState.Processing; row.LeaseOwner = "dead"; row.LeaseUntil = clock.Now.AddSeconds(-1); await db.SaveChangesAsync();
        await service.RunBatch("c", default);
        Assert.Equal(1, sender.Calls); Assert.Equal(DispatchState.Uncertain, (await db.DispatchMessages.AsNoTracking().SingleAsync()).State);
    }

    [Fact]
    public async Task StoredProcedureAdapterRejectsEveryRecipientExceptAuthorizedTestAddressBeforeDatabaseUse()
    {
        var sender = new StoredProcedureEmailSender(new EmailDeliveryOptions(), "Server=unreachable.invalid;Database=test;Integrated Security=true");
        var error = await Assert.ThrowsAsync<EmailSendException>(() => sender.Send(new("id", "someone@example.com", "s", "b", []), default));
        Assert.False(error.OutcomeUncertain); Assert.Contains("nem engedélyezett", error.Message);
    }

    [Fact]
    public async Task UncertainDeliveryCanBeManuallyReconciledWithVersionAndEvidence()
    {
        using var factory = new ApiFactory(); using var client = factory.CreateClient(); await client.GetAsync("/health");
        Guid id; long version;
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<BillingDbContext>(); await Seed(db, DateTimeOffset.UtcNow);
            var row = await db.DispatchMessages.SingleAsync(); row.State = DispatchState.Uncertain; row.Version++; await db.SaveChangesAsync(); id = row.Id; version = row.Version;
        }
        var response = await client.PostAsJsonAsync($"/api/dispatch/{id}/reconcile", new DispatchReconciliation(version, true, "Provider console confirmed delivery", "provider-confirmed"));
        response.EnsureSuccessStatusCode(); var result = (await response.Content.ReadFromJsonAsync<DispatchDto>())!;
        Assert.Equal(DispatchState.Sent, result.State); Assert.Equal("provider-confirmed", result.ProviderMessageId);
        Assert.Equal(System.Net.HttpStatusCode.Conflict, (await client.PostAsJsonAsync($"/api/dispatch/{id}/reconcile", new DispatchReconciliation(version, false, "stale"))).StatusCode);
    }

    [Fact]
    public async Task RevertingQueuesSeparateIdempotentNotification()
    {
        using var factory = new ApiFactory(); using var client = factory.CreateClient();
        var input = DomainTests.Input("BR10 revert notification"); input.RecipientEmail = "richard.havasi@ps-bpo.com";
        var created = (await (await client.PostAsJsonAsync("/api/invoices", input)).Content.ReadFromJsonAsync<InvoiceDto>())!;
        var approved = (await (await client.PostAsJsonAsync($"/api/invoices/{created.Id}/status", new TransitionRequest(RequestStatus.Approved, created.Version))).Content.ReadFromJsonAsync<InvoiceDto>())!;
        var submitted = (await (await client.PostAsJsonAsync($"/api/invoices/{created.Id}/status", new TransitionRequest(RequestStatus.Submitted, approved.Version))).Content.ReadFromJsonAsync<InvoiceDto>())!;
        var revertedResponse = await client.PostAsJsonAsync($"/api/invoices/{created.Id}/status", new TransitionRequest(RequestStatus.Reverted, submitted.Version, "Incorrect form"));
        revertedResponse.EnsureSuccessStatusCode();
        await using var scope = factory.Services.CreateAsyncScope(); var db = scope.ServiceProvider.GetRequiredService<BillingDbContext>();
        var message = await db.DispatchMessages.SingleAsync();
        Assert.Equal(DispatchKind.RevertNotification, message.Kind); Assert.StartsWith("revert:", message.IdempotencyKey); Assert.Equal(created.Input.RecipientEmail, message.Recipient);
    }

    private static async Task Seed(BillingDbContext db, DateTimeOffset now)
    {
        var input = DomainTests.Input("BR10"); var totals = InvoicePolicy.Calculate(input);
        var invoice = new Invoice { Id = 12345, Name = "BR10", Company = input.Company, CustomerCode = input.CustomerCode, CustomerName = input.CustomerName, GenerationKey = Guid.NewGuid().ToString("N"), Currency = input.Currency, InvoiceDate = input.InvoiceDate, PerformanceDate = totals.PerformanceDate, Data = input, Totals = totals };
        db.Invoices.Add(invoice);
        db.DispatchMessages.Add(new DispatchMessage { InvoiceId = invoice.Id, Recipient = "richard.havasi@ps-bpo.com", Subject = "test", Body = "test", IdempotencyKey = $"invoice:{invoice.Id:N}:test", Kind = DispatchKind.Invoice, CreatedAt = now, Version = 1 });
        await db.SaveChangesAsync();
    }
}
