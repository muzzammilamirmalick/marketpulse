using System.Text.Json;

namespace MarketPulse.Api.Sources.Fake;

// Loads the saved sample files once and keeps them in memory.
// The sample data ends on a fixed date, so we move every date forward by whole
// weeks to make the newest bar land close to today. Whole weeks keep weekdays as weekdays.
public class SampleDataStore
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    private readonly List<TickerInfo> _tickers;
    private readonly Dictionary<string, List<SamplePrice>> _prices;
    private readonly List<SampleNews> _news;
    private readonly TimeProvider _clock;

    public SampleDataStore(TimeProvider clock, string? folder = null)
    {
        _clock = clock;
        folder ??= Path.Combine(AppContext.BaseDirectory, "SampleData");

        _tickers = Read<List<TickerInfo>>(folder, "tickers.json");
        _prices = Read<Dictionary<string, List<SamplePrice>>>(folder, "prices.json");
        _news = Read<List<SampleNews>>(folder, "news.json");
    }

    public IReadOnlyList<TickerInfo> Tickers => _tickers;

    public IReadOnlyList<PricePoint> GetPrices(string symbol)
    {
        if (!_prices.TryGetValue(symbol, out var rows))
        {
            return [];
        }

        int shift = DaysToShift();
        return rows.Select(r => new PricePoint(r.Date.AddDays(shift), r.Close)).ToList();
    }

    public IReadOnlyList<NewsItem> GetNews(string symbol)
    {
        int shift = DaysToShift();
        DateTime now = _clock.GetUtcNow().UtcDateTime;

        return _news
            .Where(n => n.Ticker == symbol)
            .Select(n => new NewsItem(n.Ticker, n.Headline, n.Source, n.Url, n.PublishedAt.AddDays(shift)))
            .Where(n => n.PublishedAtUtc <= now)
            .ToList();
    }

    public int DaysToShift()
    {
        DateOnly lastSampleDay = _prices.Values.First().Max(p => p.Date);
        DateOnly today = DateOnly.FromDateTime(_clock.GetUtcNow().UtcDateTime);
        int weeks = (today.DayNumber - lastSampleDay.DayNumber) / 7;
        return weeks * 7;
    }

    private static T Read<T>(string folder, string fileName)
    {
        string json = File.ReadAllText(Path.Combine(folder, fileName));
        return JsonSerializer.Deserialize<T>(json, JsonOptions)
            ?? throw new InvalidOperationException($"Sample file {fileName} is empty.");
    }

    private record SamplePrice(DateOnly Date, decimal Close);

    private record SampleNews(string Ticker, string Headline, string Source, string Url, DateTime PublishedAt);
}
