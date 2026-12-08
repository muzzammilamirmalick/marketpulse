using MarketPulse.Api.Scoring;

namespace MarketPulse.Tests.Scoring;

public class ScorerTests
{
    private readonly KeywordHeadlineScorer _keywords = new();

    [Fact]
    public async Task Keywords_PositiveHeadline_ScoresAboveZero()
    {
        var result = await _keywords.ScoreAsync("Zephyrline beats estimates and raises guidance");
        Assert.True(result.Score > 0);
        Assert.Contains("beats", result.Reason);
    }

    [Fact]
    public async Task Keywords_NegativeHeadline_ScoresBelowZero()
    {
        var result = await _keywords.ScoreAsync("Vexla recalls cars, shares fall");
        Assert.True(result.Score < 0);
    }

    [Fact]
    public async Task Keywords_NoSignalWords_IsNeutral()
    {
        var result = await _keywords.ScoreAsync("Quillwind hosts developer conference");
        Assert.Equal(0, result.Score);
    }

    [Fact]
    public void ClaudeParse_ReadsScoreAndReason()
    {
        var result = ClaudeHeadlineScorer.Parse("{\"score\": 0.734, \"reason\": \" Earnings beat. \"}");
        Assert.Equal(0.73, result.Score);
        Assert.Equal("Earnings beat.", result.Reason);
    }

    [Fact]
    public void ClaudeParse_ClampsOutOfRangeScores()
    {
        Assert.Equal(-1, ClaudeHeadlineScorer.Parse("{\"score\": -3, \"reason\": \"x\"}").Score);
    }

    [Fact]
    public void ClaudeParse_BadJson_ThrowsScoringFailed()
    {
        Assert.Throws<ScoringFailedException>(() => ClaudeHeadlineScorer.Parse("not json"));
    }

    [Fact]
    public async Task TemplateSummary_MentionsCountToneAndExtremes()
    {
        var writer = new TemplateSummaryWriter();
        string text = await writer.WriteAsync("ZPHR",
        [
            new ScoredHeadline("Zephyrline beats estimates", 0.8),
            new ScoredHeadline("Zephyrline faces lawsuit", -0.5),
            new ScoredHeadline("Zephyrline raises dividend", 0.6),
        ]);

        Assert.StartsWith("3 headlines for ZPHR, mildly positive overall (average +0.30).", text);
        Assert.Contains("Most positive: \"Zephyrline beats estimates\"", text);
        Assert.Contains("Most negative: \"Zephyrline faces lawsuit\"", text);
    }
}
