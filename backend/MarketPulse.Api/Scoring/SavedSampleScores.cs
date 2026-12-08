using System.Text.Json;

namespace MarketPulse.Api.Scoring;

// Scores written ahead of time for every sample headline (SampleData/scores.json).
// Used when there is no Anthropic key, or when the hourly AI budget is used up.
public class SavedSampleScores
{
    public const string SourceName = "saved sample score";

    private readonly Dictionary<string, SavedScore> _scores;

    public SavedSampleScores(string? folder = null)
    {
        folder ??= Path.Combine(AppContext.BaseDirectory, "SampleData");
        string json = File.ReadAllText(Path.Combine(folder, "scores.json"));
        var raw = JsonSerializer.Deserialize<Dictionary<string, SavedScore>>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? [];

        // Match on lower case text so small differences in capitals still find the score.
        _scores = raw.ToDictionary(pair => Normalize(pair.Key), pair => pair.Value);
    }

    public int Count => _scores.Count;

    public ScoreResult? Find(string headline)
    {
        return _scores.TryGetValue(Normalize(headline), out SavedScore? saved)
            ? new ScoreResult(saved.Score, saved.Reason, SourceName)
            : null;
    }

    private static string Normalize(string headline) => headline.Trim().ToLowerInvariant();

    private record SavedScore(double Score, string Reason);
}
