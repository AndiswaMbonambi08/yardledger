using YardLedger.Infrastructure.Billing;

namespace YardLedger.Api.Billing;

public sealed class ArrearsReminderWorker(
    IServiceScopeFactory scopes,
    ILogger<ArrearsReminderWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromHours(1));

        do
        {
            try
            {
                using var scope = scopes.CreateScope();

                await scope.ServiceProvider
                    .GetRequiredService<ArrearsReminderRun>()
                    .RunAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Do not log exception details or financial information.
                logger.LogWarning("Arrears reminder run failed.");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
