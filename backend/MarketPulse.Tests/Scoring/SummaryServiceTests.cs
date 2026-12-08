using MarketPulse.Api.Data;
using MarketPulse.Api.Scoring;
using MarketPulse.Tests.Helpers;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;

namespace MarketPulse.Tests.Scoring;

public class SummaryServiceTests
{
    private readonly AppDbContext _db = TestDb.Create();
    private readonly Mock<ISummaryWriter> _writer = new();
    private static readonly DateTime Today = new(2026, 12, 8, 15, 0, 0);

    private SummaryService CreateService() => new(
        _db, _writer.Object, Options.Create(new ScoringOptions()), new FixedClock(Today),
        NullLogger<SummaryService>.Instance);

    private void AddScoredArticle(string headline, double score)
    {
        _db.Articles.Add(new Article
        {
            Symbol = "AAPL",
            Headline = headline,
            Url = Guid.NewGuid().ToString(),
            PublishedAtUtc = Today.AddHours(-1),
            HeadlineScore = new HeadlineScore { HeadlineHash = Guid.NewGuid().ToString(), Headline = headline, Score = score },
        });
        _db.SaveChanges();
    }

    [Fact]
    public async Task WritesSummary_AndOnlyRewritesWhenNewHeadlinesArrive()
    {
        _writer.Setup(w => w.WriteAsync("AAPL", It.IsAny<IReadOnlyList<ScoredHeadline>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("Summary text");
        AddScoredArticle("A", 0.4);
        AddScoredArticle("B", -0.2);

        await CreateService().UpdateSummariesAsync("AAPL");
        await CreateService().UpdateSummariesAsync("AAPL");

        DailySummary summary = _db.DailySummaries.Single();
        Assert.Equal(2, summary.HeadlineCount);
        Assert.Equal(0.1, summary.AverageScore, 3);
        _writer.Verify(w => w.WriteAsync(It.IsAny<string>(), It.IsAny<IReadOnlyList<ScoredHeadline>>(), It.IsAny<CancellationToken>()), Times.Once);

        AddScoredArticle("C", 0.9);
        await CreateService().UpdateSummariesAsync("AAPL");

        Assert.Equal(3, _db.DailySummaries.Single().HeadlineCount);
        _writer.Verify(w => w.WriteAsync(It.IsAny<string>(), It.IsAny<IReadOnlyList<ScoredHeadline>>(), It.IsAny<CancellationToken>()), Times.Exactly(2));
    }
}
