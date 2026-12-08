namespace MarketPulse.Api.Scoring;

// Score runs from -1 (very negative) to +1 (very positive).
public record ScoreResult(double Score, string Reason);

public interface IHeadlineScorer
{
    // Saved with each score so we know where it came from.
    string Name { get; }

    Task<ScoreResult> ScoreAsync(string headline, CancellationToken cancellationToken = default);
}

// Thrown when a headline could not be scored. The headline is not cached, so it is retried later.
public class ScoringFailedException(string message) : Exception(message);
