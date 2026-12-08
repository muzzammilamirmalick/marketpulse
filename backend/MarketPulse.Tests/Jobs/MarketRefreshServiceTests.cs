using MarketPulse.Api.Data;
using MarketPulse.Api.Jobs;
using MarketPulse.Api.Sources;
using MarketPulse.Tests.Helpers;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace MarketPulse.Tests.Jobs;

public class MarketRefreshServiceTests
{
    private readonly AppDbContext _db = TestDb.Create();
    private readonly Mock<IMarketDataSource> _market = new();
    private readonly Mock<INewsSource> _news = new();
    private readonly FixedClock _clock = new(new DateTime(2026, 12, 8, 12, 0, 0));

    private MarketRefreshService CreateService() =>
        new(_db, _market.Object, _news.Object, _clock, NullLogger<MarketRefreshService>.Instance);

    private void GivenPrices(params decimal[] closes)
    {
        var points = closes.Select((c, i) => new PricePoint(new DateOnly(2026, 12, 1).AddDays(i), c)).ToList();
        _market.Setup(m => m.GetDailyClosesAsync("AAPL", It.IsAny<CancellationToken>())).ReturnsAsync(points);
    }

    private void GivenNews(params string[] urls)
    {
        var items = urls.Select(u => new NewsItem("AAPL", "Headline " + u, "Sample Wire", u, _clock.Now)).ToList();
        _news.Setup(n => n.GetNewsAsync("AAPL", It.IsAny<CancellationToken>())).ReturnsAsync(items);
    }

    [Fact]
    public async Task SavesPricesNewsAndLastUpdatedTimes()
    {
        GivenPrices(100, 101, 102);
        GivenNews("u1", "u2");

        await CreateService().RefreshAsync("AAPL");

        Assert.Equal(3, _db.DailyPrices.Count());
        Assert.Equal(2, _db.Articles.Count());
        Stock stock = _db.Stocks.Single();
        Assert.Equal(_clock.Now, stock.PricesUpdatedAtUtc);
        Assert.Equal(_clock.Now, stock.NewsUpdatedAtUtc);
        Assert.Null(stock.LastError);
    }

    [Fact]
    public async Task RunningTwice_DoesNotDuplicateRows_AndUpdatesLatestClose()
    {
        GivenPrices(100, 101);
        GivenNews("u1");
        await CreateService().RefreshAsync("AAPL");

        GivenPrices(100, 105, 106);
        GivenNews("u1", "u2", "u2");
        await CreateService().RefreshAsync("AAPL");

        Assert.Equal(3, _db.DailyPrices.Count());
        Assert.Equal(105, _db.DailyPrices.Single(p => p.Date == new DateOnly(2026, 12, 2)).Close);
        Assert.Equal(2, _db.Articles.Count());
    }

    [Fact]
    public async Task ProviderFailure_IsRecordedWithoutThrowing()
    {
        _market.Setup(m => m.GetDailyClosesAsync("AAPL", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("timeout"));

        await CreateService().RefreshAsync("AAPL");

        Assert.NotNull(_db.Stocks.Single().LastError);
        Assert.Null(_db.Stocks.Single().PricesUpdatedAtUtc);
    }
}
