using MarketPulse.Api.Data;
using MarketPulse.Api.Sources;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace MarketPulse.Api.Jobs;

// Runs in the background for the life of the app.
// Every RefreshMinutes it refreshes every ticker on any watchlist.
// In between, it handles tickers that were just added by a user.
public class MarketDataWorker(
    IServiceScopeFactory scopeFactory,
    RefreshQueue queue,
    IOptions<MarketDataOptions> options,
    ILogger<MarketDataWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        TimeSpan interval = TimeSpan.FromMinutes(options.Value.RefreshMinutes);

        while (!stoppingToken.IsCancellationRequested)
        {
            await RunOnceAsync(stoppingToken);
            await HandleQueuedTickersAsync(interval, stoppingToken);
        }
    }

    // Refreshes every watched ticker once. Public so tests can call it directly.
    public async Task RunOnceAsync(CancellationToken cancellationToken)
    {
        List<string> symbols;
        using (IServiceScope scope = scopeFactory.CreateScope())
        {
            AppDbContext db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            symbols = await db.WatchlistItems.Select(w => w.Symbol).Distinct().ToListAsync(cancellationToken);
        }

        logger.LogInformation("Refreshing {Count} tickers", symbols.Count);
        foreach (string symbol in symbols)
        {
            await RefreshOneAsync(symbol, cancellationToken);
        }
    }

    public async Task RefreshOneAsync(string symbol, CancellationToken cancellationToken)
    {
        // A fresh scope per ticker gives each one its own DbContext,
        // so one bad ticker cannot leave half-saved changes for the next.
        using IServiceScope scope = scopeFactory.CreateScope();
        try
        {
            var pipeline = scope.ServiceProvider.GetRequiredService<TickerPipeline>();
            await pipeline.RunAsync(symbol, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError("Pipeline failed for {Symbol}: {Message}", symbol, ex.Message);
        }
    }

    private async Task HandleQueuedTickersAsync(TimeSpan interval, CancellationToken stoppingToken)
    {
        // Wait for queued tickers until the next scheduled run is due.
        using var untilNextRun = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
        untilNextRun.CancelAfter(interval);
        try
        {
            while (true)
            {
                string symbol = await queue.DequeueAsync(untilNextRun.Token);
                await RefreshOneAsync(symbol, stoppingToken);
            }
        }
        catch (OperationCanceledException) when (!stoppingToken.IsCancellationRequested)
        {
            // Time for the next scheduled run.
        }
    }
}
