using MarketPulse.Api.Data;
using MarketPulse.Api.Scoring;
using MarketPulse.Tests.Helpers;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;

namespace MarketPulse.Tests.Scoring;

public class ScoringServiceTests
{
    private readonly AppDbContext _db = TestDb.Create();
    private readonly Mock<IHeadlineScorer> _scorer = new();

    public ScoringServiceTests()
    {
        _scorer.Setup(s => s.Name).Returns("mock");
        _scorer.Setup(s => s.ScoreAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ScoreResult(0.5, "Sounds good."));
    }

    private ScoringService CreateService(int limit = 40) => new(
        _db,
        _scorer.Object,
        Options.Create(new ScoringOptions { MaxNewHeadlinesPerRun = limit }),
        new FixedClock(new DateTime(2026, 12, 8)),
        NullLogger<ScoringService>.Instance);

    private void AddArticle(string headline, int minutesAgo = 0)
    {
        _db.Articles.Add(new Article
        {
            Symbol = "ZPHR",
            Headline = headline,
            Url = Guid.NewGuid().ToString(),
            PublishedAtUtc = new DateTime(2026, 12, 8).AddMinutes(-minutesAgo),
        });
        _db.SaveChanges();
    }

    [Fact]
    public async Task SameHeadline_IsOnlyScoredOnce()
    {
        var service = CreateService();

        await service.GetOrScoreAsync("Zephyrline beats estimates");
        await _db.SaveChangesAsync();
        await service.GetOrScoreAsync("Zephyrline beats estimates");

        _scorer.Verify(s => s.ScoreAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
        Assert.Single(_db.HeadlineScores);
    }

    [Fact]
    public async Task CacheIgnoresCaseAndExtraSpaces()
    {
        var service = CreateService();

        await service.GetOrScoreAsync("Zephyrline beats estimates");
        await service.GetOrScoreAsync("  zephyrline   BEATS estimates ");

        Assert.Equal(1, service.ScorerCalls);
    }

    [Fact]
    public async Task ScorePending_SharesOneScoreBetweenDuplicateHeadlines()
    {
        AddArticle("Zephyrline raises guidance");
        AddArticle("Zephyrline raises guidance");
        AddArticle("Zephyrline names new board member");

        await CreateService().ScorePendingAsync("ZPHR");

        Assert.All(_db.Articles, a => Assert.NotNull(a.HeadlineScoreId));
        Assert.Equal(2, _db.HeadlineScores.Count());
    }

    [Fact]
    public async Task ScorePending_StopsAtLimit_ButStillUsesCachedScores()
    {
        _db.HeadlineScores.Add(new HeadlineScore
        {
            HeadlineHash = ScoringService.HashHeadline("Old cached headline"),
            Headline = "Old cached headline",
            Score = -0.3,
        });
        AddArticle("New one", minutesAgo: 1);
        AddArticle("New two", minutesAgo: 2);
        AddArticle("Old cached headline", minutesAgo: 3);

        var service = CreateService(limit: 1);
        await service.ScorePendingAsync("ZPHR");

        Assert.Equal(1, service.ScorerCalls);
        Assert.NotNull(_db.Articles.Single(a => a.Headline == "New one").HeadlineScoreId);
        Assert.Null(_db.Articles.Single(a => a.Headline == "New two").HeadlineScoreId);
        Assert.NotNull(_db.Articles.Single(a => a.Headline == "Old cached headline").HeadlineScoreId);
    }

    [Fact]
    public async Task FailedScore_IsNotCached_SoItCanBeRetried()
    {
        _scorer.Setup(s => s.ScoreAsync("Bad one", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ScoringFailedException("declined"));
        AddArticle("Bad one");

        await CreateService().ScorePendingAsync("ZPHR");

        Assert.Empty(_db.HeadlineScores);
        Assert.Null(_db.Articles.Single().HeadlineScoreId);
    }

    [Fact]
    public void Hash_IsStableAndHex()
    {
        string hash = ScoringService.HashHeadline("Hello");
        Assert.Equal(64, hash.Length);
        Assert.Equal(hash, ScoringService.HashHeadline("hello "));
    }
}
