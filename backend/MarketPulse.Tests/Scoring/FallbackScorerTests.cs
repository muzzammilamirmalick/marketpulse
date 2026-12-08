using MarketPulse.Api.Scoring;
using MarketPulse.Tests.Helpers;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace MarketPulse.Tests.Scoring;

public class FallbackScorerTests
{
    private const string SampleHeadline = "Zephyrline beats quarterly earnings estimates";

    private readonly Mock<IHeadlineScorer> _claude = new();
    private readonly SavedSampleScores _saved = new();
    private readonly FixedClock _clock = new(new DateTime(2026, 12, 8, 10, 0, 0));

    public FallbackScorerTests()
    {
        _claude.Setup(c => c.Name).Returns("claude-opus-5-5");
        _claude.Setup(c => c.ScoreAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ScoreResult(0.9, "From Claude"));
    }

    private FallbackScorer Create(bool withClaude, int budget = 5) => new(
        withClaude ? _claude.Object : null,
        new AiBudget(budget, _clock),
        _saved,
        new KeywordHeadlineScorer(),
        NullLogger<FallbackScorer>.Instance);

    [Fact]
    public async Task UsesClaudeWhileBudgetLasts()
    {
        var result = await Create(withClaude: true).ScoreAsync(SampleHeadline);

        Assert.Equal(0.9, result.Score);
        Assert.Equal("claude-opus-5-5", result.ScoredBy);
    }

    [Fact]
    public async Task WhenBudgetIsUsedUp_FallsBackToSavedSampleScore()
    {
        var scorer = Create(withClaude: true, budget: 1);

        await scorer.ScoreAsync("first headline uses the only call");
        var result = await scorer.ScoreAsync(SampleHeadline);

        Assert.Equal(SavedSampleScores.SourceName, result.ScoredBy);
        Assert.Equal(0.7, result.Score);
        _claude.Verify(c => c.ScoreAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task WithNoKey_NeverCallsClaude_AndUsesKeywordsForUnknownHeadlines()
    {
        var result = await Create(withClaude: false).ScoreAsync("Unknown company beats and raises");

        Assert.Equal("keywords", result.ScoredBy);
        Assert.True(result.Score > 0);
    }

    [Fact]
    public async Task ClaudeError_FallsBackInsteadOfFailing()
    {
        _claude.Setup(c => c.ScoreAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("network down"));

        var result = await Create(withClaude: true).ScoreAsync(SampleHeadline);

        Assert.Equal(SavedSampleScores.SourceName, result.ScoredBy);
    }

    [Fact]
    public async Task SummaryWriter_UsesTemplateWhenBudgetIsUsedUp()
    {
        var claudeWriter = new Mock<ISummaryWriter>();
        claudeWriter.Setup(w => w.WriteAsync(It.IsAny<string>(), It.IsAny<IReadOnlyList<ScoredHeadline>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("Claude summary");
        var writer = new FallbackSummaryWriter(claudeWriter.Object, new AiBudget(1, _clock), new TemplateSummaryWriter(), NullLogger<FallbackSummaryWriter>.Instance);
        ScoredHeadline[] headlines = [new("Zephyrline beats estimates", 0.7)];

        string first = await writer.WriteAsync("ZPHR", headlines);
        string second = await writer.WriteAsync("ZPHR", headlines);

        Assert.Equal("Claude summary", first);
        Assert.StartsWith("1 headline for ZPHR", second);
    }
}
