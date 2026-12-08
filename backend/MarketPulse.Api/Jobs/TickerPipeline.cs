using MarketPulse.Api.Alerts;
using MarketPulse.Api.Data;
using MarketPulse.Api.Scoring;
using MarketPulse.Api.Signals;

namespace MarketPulse.Api.Jobs;

// The steps the background job runs for each ticker, in order.
public class TickerPipeline(
    MarketRefreshService refresh,
    ScoringService scoring,
    SummaryService summaries,
    SignalService signals,
    AlertService alerts)
{
    public async Task RunAsync(string symbol, CancellationToken cancellationToken)
    {
        await refresh.RefreshAsync(symbol, cancellationToken);
        await scoring.ScorePendingAsync(symbol, cancellationToken);
        await summaries.UpdateSummariesAsync(symbol, cancellationToken);

        List<Signal> newSignals = await signals.EvaluateAsync(symbol, cancellationToken);
        await alerts.CreateAlertsAsync(newSignals, cancellationToken);
    }
}
