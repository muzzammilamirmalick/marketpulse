using System.Globalization;

namespace MarketPulse.Api.Analysis;

public record CorrelationResult(
    int PositiveDays,
    int FollowedByRise,
    double? RiseRate,
    int AllDays,
    double? BaselineRiseRate,
    bool EnoughData,
    string Message);

// Answers one question: after a day with positive news, how often did the price rise next?
// It also reports how often the price rose on any day, because a stock that rises
// 55% of all days is not impressive if it also rises 55% after good news.
public static class CorrelationCalculator
{
    public const double PositiveDayThreshold = 0.1;
    public const int MinimumDays = 10;

    public static CorrelationResult Calculate(IReadOnlyList<DailySentiment> sentiment, IReadOnlyList<DailyClose> closes)
    {
        List<DailyClose> sorted = closes.OrderBy(c => c.Date).ToList();

        int positiveDays = 0;
        int followedByRise = 0;
        foreach (DailySentiment day in sentiment.Where(d => d.AverageScore > PositiveDayThreshold))
        {
            // News can land on a weekend, so compare the last close on or before the news day
            // with the first close after it.
            DailyClose? before = sorted.LastOrDefault(c => c.Date <= day.Date);
            DailyClose? after = sorted.FirstOrDefault(c => c.Date > day.Date);
            if (before is null || after is null)
            {
                continue;
            }

            positiveDays++;
            if (after.Close > before.Close)
            {
                followedByRise++;
            }
        }

        int allDays = Math.Max(0, sorted.Count - 1);
        int risingDays = Enumerable.Range(1, allDays).Count(i => sorted[i].Close > sorted[i - 1].Close);

        double? riseRate = positiveDays > 0 ? Math.Round((double)followedByRise / positiveDays, 3) : null;
        double? baseline = allDays > 0 ? Math.Round((double)risingDays / allDays, 3) : null;
        bool enough = positiveDays >= MinimumDays;

        return new CorrelationResult(positiveDays, followedByRise, riseRate, allDays, baseline, enough,
            BuildMessage(positiveDays, followedByRise, riseRate, baseline, enough));
    }

    private static string BuildMessage(int positiveDays, int followedByRise, double? riseRate, double? baseline, bool enough)
    {
        if (!enough)
        {
            return $"Not enough data yet. There are {positiveDays} positive news days with a next-day price, " +
                   $"and at least {MinimumDays} are needed before the number means anything.";
        }

        string message = $"After {positiveDays} positive news days, the price rose the next day {followedByRise} times ({Percent(riseRate)}).";
        if (baseline is not null)
        {
            message += $" On all days it rose {Percent(baseline)} of the time.";
        }
        return message;
    }

    private static string Percent(double? rate) =>
        rate is null ? "n/a" : (rate.Value * 100).ToString("0", CultureInfo.InvariantCulture) + "%";
}
