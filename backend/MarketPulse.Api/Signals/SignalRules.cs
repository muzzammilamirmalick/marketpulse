using System.Globalization;

namespace MarketPulse.Api.Signals;

public record SignalResult(string Type, string Message, double Value, double Baseline, double Threshold);

// Plain rules with fixed thresholds, so every signal can be explained with its numbers.
public static class SignalRules
{
    public const string SentimentDropType = "SentimentDrop";
    public const string PriceMoveType = "PriceMove";
    public const string NewsSpikeType = "NewsSpike";

    // Today's average score is at least this much below the 7-day average.
    public const double SentimentDropThreshold = 0.4;

    // The price moved more than this many percent from the previous close.
    public const double PriceMovePercent = 3.0;

    // Today has at least this many times the normal number of headlines...
    public const double NewsSpikeMultiplier = 2.0;

    // ...and at least this many headlines, so 2 instead of 1 does not count as a spike.
    public const int NewsSpikeMinimum = 5;

    // Need this many earlier days with news before comparing to "normal".
    public const int MinHistoryDays = 3;

    public static SignalResult? SentimentDrop(double todayAverage, IReadOnlyList<double> previousDailyAverages)
    {
        if (previousDailyAverages.Count < MinHistoryDays)
        {
            return null;
        }

        double baseline = previousDailyAverages.Average();
        double drop = baseline - todayAverage;
        if (drop < SentimentDropThreshold)
        {
            return null;
        }

        string message = $"Sentiment fell to {Fmt(todayAverage)} from a 7-day average of {Fmt(baseline)} " +
                         $"(a drop of {Fmt(drop)}, alert level {Fmt(SentimentDropThreshold)}).";
        return new SignalResult(SentimentDropType, message, Round(todayAverage), Round(baseline), SentimentDropThreshold);
    }

    public static SignalResult? PriceMove(decimal previousClose, decimal close)
    {
        if (previousClose <= 0)
        {
            return null;
        }

        double percent = (double)((close - previousClose) / previousClose * 100);
        if (Math.Abs(percent) <= PriceMovePercent)
        {
            return null;
        }

        string direction = percent > 0 ? "rose" : "fell";
        string message = $"Price {direction} {Math.Abs(percent).ToString("0.0", CultureInfo.InvariantCulture)}% " +
                         $"from {previousClose.ToString("0.00", CultureInfo.InvariantCulture)} to {close.ToString("0.00", CultureInfo.InvariantCulture)} " +
                         $"(alert level {PriceMovePercent}%).";
        return new SignalResult(PriceMoveType, message, Round(percent), (double)previousClose, PriceMovePercent);
    }

    public static SignalResult? NewsSpike(int todayCount, IReadOnlyList<int> previousDailyCounts)
    {
        if (previousDailyCounts.Count(c => c > 0) < MinHistoryDays)
        {
            return null;
        }

        double normal = previousDailyCounts.Average();
        double needed = Math.Max(NewsSpikeMinimum, normal * NewsSpikeMultiplier);
        if (todayCount < needed)
        {
            return null;
        }

        string message = $"{todayCount} headlines today compared to a normal {normal.ToString("0.0", CultureInfo.InvariantCulture)} a day " +
                         $"(alert level {needed.ToString("0.0", CultureInfo.InvariantCulture)}).";
        return new SignalResult(NewsSpikeType, message, todayCount, Round(normal), Round(needed));
    }

    private static double Round(double value) => Math.Round(value, 3);

    private static string Fmt(double value) => value.ToString("+0.00;-0.00;0.00", CultureInfo.InvariantCulture);
}
