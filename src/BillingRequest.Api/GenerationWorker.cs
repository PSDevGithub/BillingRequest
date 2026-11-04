using BillingRequest.Infrastructure;
using Microsoft.Extensions.Options;

namespace BillingRequest.Api;

public sealed class GenerationOptions
{
    public bool Enabled { get; set; }
    public int IntervalMinutes { get; set; } = 15;
    public string TimeZone { get; set; } = "Europe/Budapest";
}

public sealed class GenerationWorker(IServiceScopeFactory scopes, IOptions<GenerationOptions> options, TimeProvider clock, ILogger<GenerationWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var settings = options.Value;
        if (!settings.Enabled) return;
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(settings.TimeZone);
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                // A fresh context per attempt prevents a failed batch from leaking tracked changes into the next run.
                await using var scope = scopes.CreateAsyncScope();
                var result = await scope.ServiceProvider.GetRequiredService<ScheduledGenerationJob>().Run(timeZone, stoppingToken);
                if (result.Created > 0) logger.LogInformation("Scheduled billing generation created {Count} forms.", result.Created);
                if (result.Errors.Count > 0) logger.LogWarning("Scheduled billing generation completed with {Count} rule errors.", result.Errors.Count);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception exception)
            {
                logger.LogError(exception, "Scheduled billing generation failed; the batch will be retried on the next interval.");
            }
            try { await Task.Delay(TimeSpan.FromMinutes(settings.IntervalMinutes), clock, stoppingToken); }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
        }
    }
}
