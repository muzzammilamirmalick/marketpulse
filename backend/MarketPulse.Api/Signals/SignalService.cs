using MarketPulse.Api.Analysis;
using MarketPulse.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace MarketPulse.Api.Signals;

// Runs the signal rules over recent days and saves any signal that has not been saved before.
public class SignalService(AppDbContext db, TimeProvider clock)
{
    // How far back to look for signals. A month gives the UI some history to show.
    public const int DaysToCheck = 30;

    public async Task<List<Signal>> EvaluateAsync(string symbol, CancellationToken cancellationToken = default)
    {
        DateOnly today = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);
        DateOnly checkFrom = today.AddDays(-DaysToCheck);

        // Load extra history before checkFrom so the first checked days have a baseline.
        DateOnly historyFrom = checkFrom.AddDays(-30);
        List<DailySentiment> sentiment = await MarketQueries.DailySentimentAsync(db, symbol, historyFrom, cancellationToken);
        Dictionary<DateOnly, int> counts = await MarketQueries.DailyNewsCountsAsync(db, symbol, historyFrom, cancellationToken);
        List<DailyClose> closes = await MarketQueries.DailyClosesAsync(db, symbol, historyFrom, cancellationToken);

        var found = new List<(DateOnly Date, SignalResult Result)>();
        found.AddRange(FindSentimentDrops(sentiment, checkFrom));
        found.AddRange(FindPriceMoves(closes, checkFrom));
        found.AddRange(FindNewsSpikes(counts, checkFrom));

        HashSet<string> existing = (await db.Signals
            .Where(s => s.Symbol == symbol && s.Date >= checkFrom)
            .Select(s => s.Type + "|" + s.Date)
            .ToListAsync(cancellationToken)).ToHashSet();

        var newSignals = new List<Signal>();
        foreach (var (date, result) in found)
        {
            if (existing.Contains(result.Type + "|" + date))
            {
                continue;
            }

            var signal = new Signal
            {
                Symbol = symbol,
                Date = date,
                Type = result.Type,
                Message = result.Message,
                Value = result.Value,
                Baseline = result.Baseline,
                Threshold = result.Threshold,
                CreatedAtUtc = clock.GetUtcNow().UtcDateTime,
            };
            db.Signals.Add(signal);
            newSignals.Add(signal);
        }

        await db.SaveChangesAsync(cancellationToken);
        return newSignals;
    }

    private static IEnumerable<(DateOnly, SignalResult)> FindSentimentDrops(List<DailySentiment> days, DateOnly checkFrom)
    {
        foreach (DailySentiment day in days.Where(d => d.Date >= checkFrom))
        {
            List<double> previous = days
                .Where(d => d.Date < day.Date && d.Date >= day.Date.AddDays(-7))
                .Select(d => d.AverageScore)
                .ToList();

            SignalResult? result = SignalRules.SentimentDrop(day.AverageScore, previous);
            if (result is not null) yield return (day.Date, result);
        }
    }

    private static IEnumerable<(DateOnly, SignalResult)> FindPriceMoves(List<DailyClose> closes, DateOnly checkFrom)
    {
        for (int i = 1; i < closes.Count; i++)
        {
            if (closes[i].Date < checkFrom) continue;

            SignalResult? result = SignalRules.PriceMove(closes[i - 1].Close, closes[i].Close);
            if (result is not null) yield return (closes[i].Date, result);
        }
    }

    private static IEnumerable<(DateOnly, SignalResult)> FindNewsSpikes(Dictionary<DateOnly, int> counts, DateOnly checkFrom)
    {
        foreach (var (date, count) in counts.Where(c => c.Key >= checkFrom))
        {
            // Normal = average headlines per day over the previous 30 days, counting quiet days as zero.
            List<int> previous = Enumerable.Range(1, 30)
                .Select(i => counts.GetValueOrDefault(date.AddDays(-i)))
                .ToList();

            SignalResult? result = SignalRules.NewsSpike(count, previous);
            if (result is not null) yield return (date, result);
        }
    }
}
