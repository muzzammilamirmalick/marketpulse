namespace MarketPulse.Api.Scoring;

// A simple word-list scorer used when no Anthropic key is set.
// It is much less accurate than Claude but lets the whole app run for free.
public class KeywordHeadlineScorer : IHeadlineScorer
{
    private static readonly string[] PositiveWords =
    [
        "beat", "beats", "raise", "raises", "upgrade", "rise", "rises", "record", "strong", "wins",
        "cheer", "buyback", "upbeat", "growth", "surge", "surges", "gain", "gains", "jump", "jumps",
    ];

    private static readonly string[] NegativeWords =
    [
        "miss", "misses", "cut", "cuts", "downgrade", "fall", "falls", "weak", "investigation",
        "recall", "recalls", "lawsuit", "loses", "problems", "warns", "slowing", "drop", "drops", "plunge",
    ];

    public string Name => "keywords";

    public Task<ScoreResult> ScoreAsync(string headline, CancellationToken cancellationToken = default)
    {
        string[] words = headline.ToLowerInvariant()
            .Split([' ', ',', '.', ':', ';', '!', '?', '"', '\''], StringSplitOptions.RemoveEmptyEntries);

        List<string> positives = words.Where(w => PositiveWords.Contains(w)).ToList();
        List<string> negatives = words.Where(w => NegativeWords.Contains(w)).ToList();
        int total = positives.Count + negatives.Count;

        if (total == 0)
        {
            return Task.FromResult(new ScoreResult(0, "No clearly positive or negative words."));
        }

        // Scale by 0.8 so the simple scorer never claims full certainty.
        double score = Math.Round(0.8 * (positives.Count - negatives.Count) / total, 2);
        string reason = Describe(positives, negatives);
        return Task.FromResult(new ScoreResult(score, reason));
    }

    private static string Describe(List<string> positives, List<string> negatives)
    {
        var parts = new List<string>();
        if (positives.Count > 0) parts.Add($"positive words: {string.Join(", ", positives)}");
        if (negatives.Count > 0) parts.Add($"negative words: {string.Join(", ", negatives)}");
        return "Found " + string.Join("; ", parts) + ".";
    }
}
