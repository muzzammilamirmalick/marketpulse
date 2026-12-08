using MarketPulse.Api.Scoring;

namespace MarketPulse.Api.Jobs;

// The steps the background job runs for each ticker, in order.
public class TickerPipeline(MarketRefreshService refresh, ScoringService scoring, SummaryService summaries)
{
    public async Task RunAsync(string symbol, CancellationToken cancellationToken)
    {
        await refresh.RefreshAsync(symbol, cancellationToken);
        await scoring.ScorePendingAsync(symbol, cancellationToken);
        await summaries.UpdateSummariesAsync(symbol, cancellationToken);
    }
}
