using YardLedger.Infrastructure.Billing;

namespace YardLedger.Api.Billing;

// Runs hourly. The database constraints make repeats and extra replicas harmless.
public sealed class BillingWorker(IServiceScopeFactory scopes, ILogger<BillingWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromHours(1));
        do
        {
            try
            {
                using var scope = scopes.CreateScope();
                await scope.ServiceProvider.GetRequiredService<BillingRun>().RunAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Billing run failed");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
