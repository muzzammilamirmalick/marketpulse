namespace MarketPulse.Api.Sources.Fake;

public class FakeNewsSource(SampleDataStore store) : INewsSource
{
    public Task<IReadOnlyList<NewsItem>> GetNewsAsync(string symbol, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(store.GetNews(symbol.ToUpperInvariant()));
    }
}
