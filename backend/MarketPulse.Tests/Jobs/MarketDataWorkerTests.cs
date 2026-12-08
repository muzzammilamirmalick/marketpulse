using MarketPulse.Api.Data;
using MarketPulse.Api.Jobs;
using MarketPulse.Api.Sources;
using MarketPulse.Tests.Helpers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;

namespace MarketPulse.Tests.Jobs;

public class MarketDataWorkerTests
{
    private readonly string _dbName = Guid.NewGuid().ToString();
    private readonly Mock<IMarketDataSource> _market = new();
    private readonly Mock<INewsSource> _news = new();

    private MarketDataWorker CreateWorker()
    {
        _market.Setup(m => m.GetDailyClosesAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([new PricePoint(new DateOnly(2026, 12, 7), 10m)]);
        _news.Setup(n => n.GetNewsAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<AppDbContext>(o => o.UseInMemoryDatabase(_dbName));
        services.AddSingleton<TimeProvider>(new FixedClock(new DateTime(2026, 12, 8)));
        services.AddSingleton(_market.Object);
        services.AddSingleton(_news.Object);
        TestServices.AddPipeline(services);

        return new MarketDataWorker(
            services.BuildServiceProvider().GetRequiredService<IServiceScopeFactory>(),
            new RefreshQueue(),
            Options.Create(new MarketDataOptions()),
            NullLogger<MarketDataWorker>.Instance);
    }

    [Fact]
    public async Task RunOnce_RefreshesEachWatchedTickerOnce()
    {
        var worker = CreateWorker();
        using (var db = TestDb.Create(_dbName))
        {
            db.WatchlistItems.AddRange(
                new WatchlistItem { UserId = "a", Symbol = "AAPL" },
                new WatchlistItem { UserId = "b", Symbol = "AAPL" },
                new WatchlistItem { UserId = "b", Symbol = "MSFT" });
            db.SaveChanges();
        }

        await worker.RunOnceAsync(CancellationToken.None);

        _market.Verify(m => m.GetDailyClosesAsync("AAPL", It.IsAny<CancellationToken>()), Times.Once);
        _market.Verify(m => m.GetDailyClosesAsync("MSFT", It.IsAny<CancellationToken>()), Times.Once);
        using var check = TestDb.Create(_dbName);
        Assert.Equal(2, check.DailyPrices.Count());
    }

    [Fact]
    public async Task RunOnce_WithEmptyWatchlist_CallsNothing()
    {
        var worker = CreateWorker();

        await worker.RunOnceAsync(CancellationToken.None);

        _market.Verify(m => m.GetDailyClosesAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
