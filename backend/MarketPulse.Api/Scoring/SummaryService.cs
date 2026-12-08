using MarketPulse.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace MarketPulse.Api.Scoring;

// Keeps one summary per ticker per day for recent days.
// A summary is only rewritten when that day gets new scored headlines.
public class SummaryService(
    AppDbContext db,
    ISummaryWriter writer,
    IOptions<ScoringOptions> options,
    TimeProvider clock,
    ILogger<SummaryService> logger)
{
    public async Task UpdateSummariesAsync(string symbol, CancellationToken cancellationToken = default)
    {
        DateTime now = clock.GetUtcNow().UtcDateTime;
        DateTime since = now.Date.AddDays(-options.Value.SummaryDays);

        var scored = await db.Articles
            .Where(a => a.Symbol == symbol && a.PublishedAtUtc >= since && a.HeadlineScore != null)
            .Select(a => new { a.PublishedAtUtc, a.Headline, a.HeadlineScore!.Score })
            .ToListAsync(cancellationToken);

        Dictionary<DateOnly, DailySummary> existing = await db.DailySummaries
            .Where(s => s.Symbol == symbol && s.Date >= DateOnly.FromDateTime(since))
            .ToDictionaryAsync(s => s.Date, cancellationToken);

        foreach (var day in scored.GroupBy(a => DateOnly.FromDateTime(a.PublishedAtUtc)))
        {
            existing.TryGetValue(day.Key, out DailySummary? summary);
            if (summary is not null && summary.HeadlineCount == day.Count())
            {
                continue;
            }

            List<ScoredHeadline> headlines = day.Select(a => new ScoredHeadline(a.Headline, a.Score)).ToList();
            try
            {
                string text = await writer.WriteAsync(symbol, headlines, cancellationToken);
                if (summary is null)
                {
                    summary = new DailySummary { Symbol = symbol, Date = day.Key };
                    db.DailySummaries.Add(summary);
                }
                summary.Text = text;
                summary.HeadlineCount = headlines.Count;
                summary.AverageScore = Math.Round(headlines.Average(h => h.Score), 3);
                summary.UpdatedAtUtc = now;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning("Could not write {Symbol} summary for {Date}: {Message}", symbol, day.Key, ex.Message);
            }
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
