using System.Globalization;
using System.Text.Json;

namespace MarketPulse.Api.Sources.AlphaVantage;

public class AlphaVantageNewsSource(AlphaVantageClient client) : INewsSource
{
    public async Task<IReadOnlyList<NewsItem>> GetNewsAsync(string symbol, CancellationToken cancellationToken = default)
    {
        using JsonDocument doc = await client.GetAsync(
            $"function=NEWS_SENTIMENT&limit=50&tickers={Uri.EscapeDataString(symbol)}", cancellationToken);

        if (!doc.RootElement.TryGetProperty("feed", out JsonElement feed))
        {
            return [];
        }

        var items = new List<NewsItem>();
        foreach (JsonElement article in feed.EnumerateArray())
        {
            // Times look like 20261204T153000 and are in US Eastern time.
            // We treat them as UTC to keep things simple; the date rarely changes.
            DateTime published = DateTime.ParseExact(
                article.GetProperty("time_published").GetString()!,
                "yyyyMMdd'T'HHmmss",
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal);

            items.Add(new NewsItem(
                symbol.ToUpperInvariant(),
                article.GetProperty("title").GetString() ?? "",
                article.GetProperty("source").GetString() ?? "",
                article.GetProperty("url").GetString() ?? "",
                published));
        }
        return items;
    }
}
