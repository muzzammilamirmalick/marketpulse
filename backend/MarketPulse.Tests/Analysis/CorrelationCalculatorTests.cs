using MarketPulse.Api.Analysis;

namespace MarketPulse.Tests.Analysis;

public class CorrelationCalculatorTests
{
    private static readonly DateOnly Monday = new(2026, 11, 2);

    // Builds closes for consecutive weekdays from a list of prices.
    private static List<DailyClose> Weekdays(params decimal[] closes)
    {
        var result = new List<DailyClose>();
        DateOnly day = Monday;
        foreach (decimal close in closes)
        {
            while (day.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday) day = day.AddDays(1);
            result.Add(new DailyClose(day, close));
            day = day.AddDays(1);
        }
        return result;
    }

    [Fact]
    public void CountsPositiveDaysAndNextDayRises()
    {
        var closes = Weekdays(100, 101, 100, 102, 103);
        var sentiment = new List<DailySentiment>
        {
            new(closes[0].Date, 0.5, 2), // next day 101 > 100: rise
            new(closes[1].Date, 0.4, 1), // next day 100 < 101: no rise
            new(closes[2].Date, -0.6, 3), // negative day, ignored
            new(closes[3].Date, 0.05, 1), // too close to neutral, ignored
        };

        var result = CorrelationCalculator.Calculate(sentiment, closes);

        Assert.Equal(2, result.PositiveDays);
        Assert.Equal(1, result.FollowedByRise);
        Assert.Equal(0.5, result.RiseRate);
    }

    [Fact]
    public void WeekendNews_ComparesFridayCloseWithMondayClose()
    {
        // Mon..Fri then Mon. Index 4 is Friday, index 5 is the next Monday.
        var closes = Weekdays(100, 100, 100, 100, 100, 110);
        DateOnly saturday = closes[4].Date.AddDays(1);

        var result = CorrelationCalculator.Calculate([new DailySentiment(saturday, 0.8, 1)], closes);

        Assert.Equal(1, result.PositiveDays);
        Assert.Equal(1, result.FollowedByRise);
    }

    [Fact]
    public void DayWithNoNextClose_IsSkipped()
    {
        var closes = Weekdays(100, 101);
        var result = CorrelationCalculator.Calculate([new DailySentiment(closes[1].Date, 0.9, 1)], closes);

        Assert.Equal(0, result.PositiveDays);
        Assert.Null(result.RiseRate);
    }

    [Fact]
    public void ReportsBaselineRiseRateOverAllDays()
    {
        var closes = Weekdays(100, 101, 102, 101, 100);
        var result = CorrelationCalculator.Calculate([], closes);

        Assert.Equal(4, result.AllDays);
        Assert.Equal(0.5, result.BaselineRiseRate);
    }

    [Fact]
    public void SaysPlainlyWhenThereIsNotEnoughData()
    {
        var closes = Weekdays(100, 101, 102);
        var result = CorrelationCalculator.Calculate([new DailySentiment(closes[0].Date, 0.5, 1)], closes);

        Assert.False(result.EnoughData);
        Assert.StartsWith("Not enough data yet.", result.Message);
        Assert.Contains("1 positive news days", result.Message);
    }

    [Fact]
    public void WithEnoughData_MessageGivesRateAndBaseline()
    {
        // 12 alternating up and down days, positive news every day.
        decimal[] prices = Enumerable.Range(0, 13).Select(i => i % 2 == 0 ? 100m : 105m).ToArray();
        var closes = Weekdays(prices);
        var sentiment = closes.Take(12).Select(c => new DailySentiment(c.Date, 0.5, 1)).ToList();

        var result = CorrelationCalculator.Calculate(sentiment, closes);

        Assert.True(result.EnoughData);
        Assert.Equal(12, result.PositiveDays);
        Assert.Equal(6, result.FollowedByRise);
        Assert.Equal("After 12 positive news days, the price rose the next day 6 times (50%). On all days it rose 50% of the time.", result.Message);
    }
}
