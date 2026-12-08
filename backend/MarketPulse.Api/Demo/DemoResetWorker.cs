using Microsoft.Extensions.Options;

namespace MarketPulse.Api.Demo;

// Once a night, deletes demo visitor accounts so the database does not fill up.
// Anyone who started a demo in the last hour keeps their session.
public class DemoResetWorker(
    IServiceScopeFactory scopeFactory,
    IOptions<DemoOptions> options,
    TimeProvider clock,
    ILogger<DemoResetWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            DateTime now = clock.GetUtcNow().UtcDateTime;
            DateTime nextRun = NextRunAfter(now, options.Value.ResetHourUtc);
            await Task.Delay(nextRun - now, clock, stoppingToken);

            try
            {
                using IServiceScope scope = scopeFactory.CreateScope();
                DemoService demo = scope.ServiceProvider.GetRequiredService<DemoService>();
                int deleted = await demo.DeleteVisitorsCreatedBeforeAsync(clock.GetUtcNow().UtcDateTime.AddHours(-1), stoppingToken);
                logger.LogInformation("Nightly demo reset removed {Count} visitor accounts", deleted);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError("Nightly demo reset failed: {Message}", ex.Message);
            }
        }
    }

    // The next time the clock reaches the reset hour, today if it has not passed yet, otherwise tomorrow.
    public static DateTime NextRunAfter(DateTime nowUtc, int resetHourUtc)
    {
        DateTime todayRun = nowUtc.Date.AddHours(resetHourUtc);
        return nowUtc < todayRun ? todayRun : todayRun.AddDays(1);
    }
}
