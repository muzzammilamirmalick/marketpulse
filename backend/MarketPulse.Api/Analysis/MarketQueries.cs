using MarketPulse.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace MarketPulse.Api.Analysis;

public record DailySentiment(DateOnly Date, double AverageScore, int HeadlineCount);

public record DailyClose(DateOnly Date, decimal Close);

// Shared queries used by the chart, the signals and the correlation view.
public static class MarketQueries
{
    // Groups scored headlines by the day they were published and averages their scores.
    public static async Task<List<DailySentiment>> DailySentimentAsync(
        AppDbContext db, string symbol, DateOnly from, CancellationToken cancellationToken = default)
    {
        DateTime fromUtc = from.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

        var rows = await db.Articles
            .Where(a => a.Symbol == symbol && a.PublishedAtUtc >= fromUtc && a.HeadlineScore != null)
            .Select(a => new { a.PublishedAtUtc, a.HeadlineScore!.Score })
            .ToListAsync(cancellationToken);

        return rows
            .GroupBy(r => DateOnly.FromDateTime(r.PublishedAtUtc))
            .Select(g => new DailySentiment(g.Key, Math.Round(g.Average(r => r.Score), 3), g.Count()))
            .OrderBy(d => d.Date)
            .ToList();
    }

    // Counts all headlines per day, scored or not, for the news volume signal.
    public static async Task<Dictionary<DateOnly, int>> DailyNewsCountsAsync(
        AppDbContext db, string symbol, DateOnly from, CancellationToken cancellationToken = default)
    {
        DateTime fromUtc = from.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

        List<DateTime> times = await db.Articles
            .Where(a => a.Symbol == symbol && a.PublishedAtUtc >= fromUtc)
            .Select(a => a.PublishedAtUtc)
            .ToListAsync(cancellationToken);

        return times.GroupBy(DateOnly.FromDateTime).ToDictionary(g => g.Key, g => g.Count());
    }

    public static Task<List<DailyClose>> DailyClosesAsync(
        AppDbContext db, string symbol, DateOnly from, CancellationToken cancellationToken = default)
    {
        return db.DailyPrices
            .Where(p => p.Symbol == symbol && p.Date >= from)
            .OrderBy(p => p.Date)
            .Select(p => new DailyClose(p.Date, p.Close))
            .ToListAsync(cancellationToken);
    }
}
