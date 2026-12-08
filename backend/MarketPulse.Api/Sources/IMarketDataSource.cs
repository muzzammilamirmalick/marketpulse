namespace MarketPulse.Api.Sources;

public interface IMarketDataSource
{
    // Returns null when the ticker does not exist, so callers can show a friendly error.
    Task<TickerInfo?> FindTickerAsync(string symbol, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PricePoint>> GetDailyClosesAsync(string symbol, CancellationToken cancellationToken = default);
}
