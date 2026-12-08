namespace MarketPulse.Api.Sources.Fake;

// Lets the app run with no API key by reading the saved sample data.
public class FakeMarketDataSource(SampleDataStore store) : IMarketDataSource
{
    public Task<TickerInfo?> FindTickerAsync(string symbol, CancellationToken cancellationToken = default)
    {
        TickerInfo? match = store.Tickers.FirstOrDefault(
            t => string.Equals(t.Symbol, symbol, StringComparison.OrdinalIgnoreCase));
        return Task.FromResult(match);
    }

    public Task<IReadOnlyList<PricePoint>> GetDailyClosesAsync(string symbol, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(store.GetPrices(symbol.ToUpperInvariant()));
    }
}
