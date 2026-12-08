using MarketPulse.Api.Sources.Fake;
using MarketPulse.Tests.Helpers;

namespace MarketPulse.Tests.Sources;

public class FakeSourceTests
{
    private static SampleDataStore CreateStore(DateTime today) => new(new FixedClock(today));

    [Fact]
    public async Task FindTicker_KnownSymbol_IsFoundIgnoringCase()
    {
        var source = new FakeMarketDataSource(CreateStore(new DateTime(2026, 12, 8)));

        var ticker = await source.FindTickerAsync("aapl");

        Assert.NotNull(ticker);
        Assert.Equal("AAPL", ticker.Symbol);
    }

    [Fact]
    public async Task FindTicker_UnknownSymbol_ReturnsNull()
    {
        var source = new FakeMarketDataSource(CreateStore(new DateTime(2026, 12, 8)));

        Assert.Null(await source.FindTickerAsync("NOPE"));
    }

    [Fact]
    public async Task DailyCloses_AreShiftedByWholeWeeksTowardToday()
    {
        // Sample data ends on Friday 2026-12-04. Three weeks later it should end on Friday 2026-12-25.
        var source = new FakeMarketDataSource(CreateStore(new DateTime(2026, 12, 29)));

        var prices = await source.GetDailyClosesAsync("MSFT");

        Assert.Equal(new DateOnly(2026, 12, 25), prices.Max(p => p.Date));
        Assert.All(prices, p => Assert.NotEqual(DayOfWeek.Saturday, p.Date.DayOfWeek));
    }

    [Fact]
    public async Task News_NeverIncludesHeadlinesFromTheFuture()
    {
        var today = new DateTime(2026, 12, 4, 10, 0, 0, DateTimeKind.Utc);
        var source = new FakeNewsSource(CreateStore(today));

        var news = await source.GetNewsAsync("NVDA");

        Assert.NotEmpty(news);
        Assert.All(news, n => Assert.True(n.PublishedAtUtc <= today));
    }
}
