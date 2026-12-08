using MarketPulse.Api.Scoring;
using MarketPulse.Tests.Helpers;

namespace MarketPulse.Tests.Scoring;

public class AiBudgetTests
{
    [Fact]
    public void AllowsTheLimit_ThenRefuses()
    {
        var budget = new AiBudget(2, new FixedClock(new DateTime(2026, 12, 8, 10, 0, 0)));

        Assert.True(budget.TryUse());
        Assert.True(budget.TryUse());
        Assert.False(budget.TryUse());
        Assert.Equal(0, budget.Remaining);
    }

    [Fact]
    public void ResetsAfterAnHour()
    {
        var clock = new FixedClock(new DateTime(2026, 12, 8, 10, 0, 0));
        var budget = new AiBudget(1, clock);
        budget.TryUse();

        clock.Now = clock.Now.AddMinutes(59);
        Assert.False(budget.TryUse());

        clock.Now = clock.Now.AddMinutes(2);
        Assert.True(budget.TryUse());
    }

    [Fact]
    public void SavedSampleScores_CoverEverySampleHeadline()
    {
        var saved = new SavedSampleScores();

        Assert.Equal(224, saved.Count);
        Assert.NotNull(saved.Find("  VEXLA recalls products over safety concerns"));
        Assert.Null(saved.Find("A headline that is not in the sample data"));
    }
}
