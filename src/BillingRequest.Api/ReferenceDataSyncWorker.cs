using BillingRequest.Application;
using BillingRequest.Contracts;
using BillingRequest.Infrastructure;
using Microsoft.Extensions.Options;

namespace BillingRequest.Api;

public sealed class ReferenceDataSyncWorker(IServiceScopeFactory scopes, IOptions<ReferenceDataSourceOptions> options, TimeProvider clock, ILogger<ReferenceDataSyncWorker> logger) : BackgroundService
{
    private sealed class WorkerUser : ICurrentUser
    {
        public string Id => "system:reference-data-sync";
        public UserRole Role => UserRole.Administrator;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var settings = options.Value;
        if (!settings.Enabled) return;
        try { await Task.Delay(TimeSpan.FromSeconds(10), clock, stoppingToken); }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { return; }
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var service = new ReferenceDataSyncService(scope.ServiceProvider.GetRequiredService<IOperationsStore>(),
                    scope.ServiceProvider.GetRequiredService<IReferenceDataSource>(), new WorkerUser(), clock);
                var result = await service.Run(stoppingToken);
                if (result.Run.Status == "Failed") logger.LogError("Business Central reference sync failed: {Message}", result.Run.Message);
                else logger.LogInformation("Business Central reference sync {Status}: +{Inserted}, ~{Updated}, -{Inactivated}, ={Unchanged}, errors {Errors}.",
                    result.Run.Status, result.Run.Inserted, result.Run.Updated, result.Run.Inactivated, result.Run.Unchanged, result.Run.Errors);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception exception) { logger.LogError(exception, "Business Central reference sync failed; it will retry on the next interval."); }
            try { await Task.Delay(TimeSpan.FromMinutes(settings.IntervalMinutes), clock, stoppingToken); }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
        }
    }
}
