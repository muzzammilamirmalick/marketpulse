namespace MarketPulse.Api.Scoring;

// The scorer the app actually uses. It tries, in order:
//   1. Claude, if a key is set and the hourly budget has room
//   2. the saved sample score for this headline, if there is one
//   3. the free keyword scorer
// So the app always shows a score, and the key owner's bill has a ceiling.
public class FallbackScorer(
    IHeadlineScorer? claude,
    AiBudget budget,
    SavedSampleScores saved,
    KeywordHeadlineScorer keywords,
    ILogger<FallbackScorer> logger) : IHeadlineScorer
{
    public bool UsesClaude => claude is not null;

    public string Name => claude?.Name ?? SavedSampleScores.SourceName;

    public async Task<ScoreResult> ScoreAsync(string headline, CancellationToken cancellationToken = default)
    {
        if (claude is not null && budget.TryUse())
        {
            try
            {
                ScoreResult result = await claude.ScoreAsync(headline, cancellationToken);
                return result with { ScoredBy = claude.Name };
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning("Claude scoring failed, using a fallback score: {Message}", ex.Message);
            }
        }

        ScoreResult? savedScore = saved.Find(headline);
        if (savedScore is not null)
        {
            return savedScore;
        }

        ScoreResult fromKeywords = await keywords.ScoreAsync(headline, cancellationToken);
        return fromKeywords with { ScoredBy = keywords.Name };
    }
}
