namespace MarketPulse.Api.Jobs;

// The steps the background job runs for each ticker, in order.
public class TickerPipeline(MarketRefreshService refresh)
{
    public async Task RunAsync(string symbol, CancellationToken cancellationToken)
    {
        await refresh.RefreshAsync(symbol, cancellationToken);
    }
}
