using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using MarketPulse.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace MarketPulse.Api.Scoring;

// Scores headlines, using the HeadlineScores table as a cache
// so the same headline is never sent to the scorer twice.
public class ScoringService(
    AppDbContext db,
    IHeadlineScorer scorer,
    IOptions<ScoringOptions> options,
    TimeProvider clock,
    ILogger<ScoringService> logger)
{
    public int ScorerCalls { get; private set; }

    // Scores every unscored article for a ticker, newest first, within the per-run limit.
    public async Task ScorePendingAsync(string symbol, CancellationToken cancellationToken = default)
    {
        List<Article> pending = await db.Articles
            .Where(a => a.Symbol == symbol && a.HeadlineScoreId == null)
            .OrderByDescending(a => a.PublishedAtUtc)
            .ToListAsync(cancellationToken);

        int callsAtStart = ScorerCalls;
        foreach (Article article in pending)
        {
            bool overLimit = ScorerCalls - callsAtStart >= options.Value.MaxNewHeadlinesPerRun;
            HeadlineScore? cached = await FindCachedAsync(article.Headline, cancellationToken);

            if (cached is null && overLimit)
            {
                // Leave the rest for the next run so one refresh cannot run up a big bill.
                continue;
            }

            try
            {
                article.HeadlineScore = cached ?? await ScoreAndCacheAsync(article.Headline, cancellationToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning("Could not score a {Symbol} headline: {Message}", symbol, ex.Message);
            }
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<HeadlineScore> GetOrScoreAsync(string headline, CancellationToken cancellationToken = default)
    {
        return await FindCachedAsync(headline, cancellationToken)
            ?? await ScoreAndCacheAsync(headline, cancellationToken);
    }

    // Lower case and single spaces, so tiny formatting differences still hit the cache.
    public static string HashHeadline(string headline)
    {
        string normalized = Regex.Replace(headline.Trim().ToLowerInvariant(), @"\s+", " ");
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(normalized));
        return Convert.ToHexString(hash);
    }

    private async Task<HeadlineScore?> FindCachedAsync(string headline, CancellationToken cancellationToken)
    {
        string hash = HashHeadline(headline);

        // Check rows added in this run first, because they are not saved to the database yet.
        return db.HeadlineScores.Local.FirstOrDefault(h => h.HeadlineHash == hash)
            ?? await db.HeadlineScores.FirstOrDefaultAsync(h => h.HeadlineHash == hash, cancellationToken);
    }

    private async Task<HeadlineScore> ScoreAndCacheAsync(string headline, CancellationToken cancellationToken)
    {
        ScorerCalls++;
        ScoreResult result = await scorer.ScoreAsync(headline, cancellationToken);

        var row = new HeadlineScore
        {
            HeadlineHash = HashHeadline(headline),
            Headline = headline,
            Score = result.Score,
            Reason = result.Reason,
            ScoredBy = result.ScoredBy ?? scorer.Name,
            ScoredAtUtc = clock.GetUtcNow().UtcDateTime,
        };
        db.HeadlineScores.Add(row);
        return row;
    }
}
