using BillingRequest.Application;
using BillingRequest.Contracts;
using BillingRequest.Domain;
using Microsoft.EntityFrameworkCore;

namespace BillingRequest.Infrastructure;

// An internal worker identity; never used by HTTP request authentication.
public sealed class ScheduledGenerationJob(BillingDbContext db, TimeProvider clock)
{
    public const string Actor = "system:billing-generation";
    private sealed class WorkerUser : ICurrentUser
    {
        public string Id => Actor;
        public UserRole Role => UserRole.Administrator;
    }

    private readonly string owner = $"{Environment.MachineName}:{Environment.ProcessId}:{Guid.NewGuid():N}";

    public async Task<GenerationResult> Run(TimeZoneInfo timeZone, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, timeZone).DateTime);
        var claimed = await db.Database.ExecuteSqlInterpolatedAsync($@"UPDATE [BackgroundLeases]
            SET [Owner] = {owner}, [LeaseUntil] = {now.AddHours(1)}
            WHERE [Name] = {"generation"} AND ([LeaseUntil] IS NULL OR [LeaseUntil] < {now} OR [Owner] = {owner})", ct);
        if (claimed == 0)
        {
            db.GenerationRuns.Add(new GenerationRun { StartedAt = now, CompletedAt = clock.GetUtcNow(), AsOf = today, Trigger = "Scheduled", Actor = Actor, Status = GenerationRunStatus.Skipped, Error = "Egy másik példány már futtatja a generálást." });
            await db.SaveChangesAsync(ct); return new GenerationResult(0, []);
        }
        var user = new WorkerUser();
        var service = new BillingService(new EfBillingStore(db, user), user, clock, new EfOperationsStore(db));
        var run = new GenerationRun { StartedAt = now, AsOf = today, Trigger = "Scheduled", Actor = Actor, Status = GenerationRunStatus.Running };
        db.GenerationRuns.Add(run); await db.SaveChangesAsync(ct);
        try
        {
            var result = await service.Generate(today, ct);
            run.Status = result.Errors.Count == 0 ? GenerationRunStatus.Succeeded : GenerationRunStatus.CompletedWithErrors;
            run.GeneratedCount = result.Created; run.CompletedAt = clock.GetUtcNow();
            run.Error = FormatErrors(result.Errors);
            await db.SaveChangesAsync(ct); return result;
        }
        catch (Exception exception)
        {
            db.ChangeTracker.Clear();
            var failed = await db.GenerationRuns.SingleAsync(x => x.Id == run.Id, CancellationToken.None);
            failed.Status = GenerationRunStatus.Failed; failed.CompletedAt = clock.GetUtcNow();
            failed.Error = exception.Message.Length <= 2000 ? exception.Message : exception.Message[..2000];
            await db.SaveChangesAsync(CancellationToken.None); throw;
        }
        finally
        {
            await db.Database.ExecuteSqlInterpolatedAsync($@"UPDATE [BackgroundLeases] SET [Owner] = NULL, [LeaseUntil] = NULL
                WHERE [Name] = {"generation"} AND [Owner] = {owner}", CancellationToken.None);
        }
    }
    private static string FormatErrors(IReadOnlyList<string> errors) => errors.Count == 0 ? "" : Limit($"{errors.Count} rule hiba:{Environment.NewLine}{string.Join(Environment.NewLine, errors)}", 2000);
    private static string Limit(string value, int length) => value.Length <= length ? value : value[..length];
}
