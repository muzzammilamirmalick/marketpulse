using System.Globalization;

namespace MarketPulse.Api.Scoring;

// Builds a short summary from the scores with fixed sentences. Used when no Anthropic key is set.
public class TemplateSummaryWriter : ISummaryWriter
{
    public Task<string> WriteAsync(string symbol, IReadOnlyList<ScoredHeadline> headlines, CancellationToken cancellationToken = default)
    {
        if (headlines.Count == 0)
        {
            return Task.FromResult($"No news for {symbol} today.");
        }

        double average = headlines.Average(h => h.Score);
        string count = headlines.Count == 1 ? "1 headline" : $"{headlines.Count} headlines";
        string summary = $"{count} for {symbol}, {Tone(average)} overall (average {average.ToString("+0.00;-0.00;0.00", CultureInfo.InvariantCulture)}).";

        ScoredHeadline best = headlines.MaxBy(h => h.Score)!;
        ScoredHeadline worst = headlines.MinBy(h => h.Score)!;
        if (best.Score > 0.2) summary += $" Most positive: \"{best.Headline}\".";
        if (worst.Score < -0.2) summary += $" Most negative: \"{worst.Headline}\".";

        return Task.FromResult(summary);
    }

    public static string Tone(double average) => average switch
    {
        > 0.4 => "clearly positive",
        > 0.1 => "mildly positive",
        < -0.4 => "clearly negative",
        < -0.1 => "mildly negative",
        _ => "mostly neutral",
    };
}
