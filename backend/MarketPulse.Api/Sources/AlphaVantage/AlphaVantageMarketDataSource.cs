using System.Globalization;
using System.Text.Json;

namespace MarketPulse.Api.Sources.AlphaVantage;

public class AlphaVantageMarketDataSource(AlphaVantageClient client) : IMarketDataSource
{
    public async Task<TickerInfo?> FindTickerAsync(string symbol, CancellationToken cancellationToken = default)
    {
        using JsonDocument doc = await client.GetAsync(
            $"function=SYMBOL_SEARCH&keywords={Uri.EscapeDataString(symbol)}", cancellationToken);

        if (!doc.RootElement.TryGetProperty("bestMatches", out JsonElement matches))
        {
            return null;
        }

        // Search is fuzzy, so only accept an exact symbol match.
        foreach (JsonElement match in matches.EnumerateArray())
        {
            string found = match.GetProperty("1. symbol").GetString() ?? "";
            if (string.Equals(found, symbol, StringComparison.OrdinalIgnoreCase))
            {
                return new TickerInfo(found.ToUpperInvariant(), match.GetProperty("2. name").GetString() ?? found);
            }
        }
        return null;
    }

    public async Task<IReadOnlyList<PricePoint>> GetDailyClosesAsync(string symbol, CancellationToken cancellationToken = default)
    {
        // "compact" is the free option and returns about 100 trading days.
        // The database keeps older days, so the 1 year view fills in over time.
        using JsonDocument doc = await client.GetAsync(
            $"function=TIME_SERIES_DAILY&outputsize=compact&symbol={Uri.EscapeDataString(symbol)}", cancellationToken);

        if (!doc.RootElement.TryGetProperty("Time Series (Daily)", out JsonElement series))
        {
            return [];
        }

        var points = new List<PricePoint>();
        foreach (JsonProperty day in series.EnumerateObject())
        {
            DateOnly date = DateOnly.ParseExact(day.Name, "yyyy-MM-dd", CultureInfo.InvariantCulture);
            decimal close = decimal.Parse(day.Value.GetProperty("4. close").GetString()!, CultureInfo.InvariantCulture);
            points.Add(new PricePoint(date, close));
        }
        return points.OrderBy(p => p.Date).ToList();
    }
}
