namespace MarketPulse.Api.Sources;

public interface INewsSource
{
    Task<IReadOnlyList<NewsItem>> GetNewsAsync(string symbol, CancellationToken cancellationToken = default);
}
