using MarketPulse.Api.Signals;

namespace MarketPulse.Tests.Signals;

public class SignalRulesTests
{
    [Fact]
    public void SentimentDrop_FiresWhenTodayIsWellBelowAverage()
    {
        var result = SignalRules.SentimentDrop(-0.3, [0.2, 0.3, 0.1]);

        Assert.NotNull(result);
        Assert.Equal(SignalRules.SentimentDropType, result.Type);
        Assert.Equal(0.2, result.Baseline, 3);
        Assert.Contains("-0.30", result.Message);
        Assert.Contains("+0.20", result.Message);
    }

    [Fact]
    public void SentimentDrop_SmallDip_DoesNotFire()
    {
        Assert.Null(SignalRules.SentimentDrop(0.0, [0.2, 0.3, 0.1]));
    }

    [Fact]
    public void SentimentDrop_NeedsEnoughHistory()
    {
        Assert.Null(SignalRules.SentimentDrop(-0.9, [0.5, 0.5]));
    }

    [Fact]
    public void SentimentDrop_ExactlyAtThreshold_Fires()
    {
        Assert.NotNull(SignalRules.SentimentDrop(0.0, [0.4, 0.4, 0.4]));
    }

    [Theory]
    [InlineData(100, 104, true)]
    [InlineData(100, 96, true)]
    [InlineData(100, 103, false)]
    [InlineData(100, 101.5, false)]
    public void PriceMove_FiresAboveThreePercentEitherWay(decimal previous, decimal close, bool fires)
    {
        Assert.Equal(fires, SignalRules.PriceMove(previous, close) is not null);
    }

    [Fact]
    public void PriceMove_MessageShowsPercentAndPrices()
    {
        var result = SignalRules.PriceMove(200m, 190m)!;

        Assert.Equal(-5, result.Value, 3);
        Assert.Equal("Price fell 5.0% from 200.00 to 190.00 (alert level 3%).", result.Message);
    }

    [Fact]
    public void PriceMove_ZeroPreviousClose_IsIgnored()
    {
        Assert.Null(SignalRules.PriceMove(0m, 10m));
    }

    [Fact]
    public void NewsSpike_FiresAtDoubleTheNormalVolume()
    {
        var result = SignalRules.NewsSpike(8, [2, 3, 1, 2, 2]);

        Assert.NotNull(result);
        Assert.Equal(2, result.Baseline, 3);
        Assert.Equal(5, result.Threshold, 3);
    }

    [Fact]
    public void NewsSpike_NeedsAtLeastTheMinimumCount()
    {
        // 4 is double the normal 2, but below the minimum of 5.
        Assert.Null(SignalRules.NewsSpike(4, [2, 2, 2, 2]));
    }

    [Fact]
    public void NewsSpike_NormalBusyDay_DoesNotFire()
    {
        Assert.Null(SignalRules.NewsSpike(9, [5, 6, 5, 6]));
    }

    [Fact]
    public void NewsSpike_NeedsHistoryWithNews()
    {
        Assert.Null(SignalRules.NewsSpike(10, [0, 0, 1, 0]));
    }
}
