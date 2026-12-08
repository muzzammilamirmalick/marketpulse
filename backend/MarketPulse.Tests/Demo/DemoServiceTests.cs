using MarketPulse.Api.Data;
using MarketPulse.Api.Demo;
using MarketPulse.Api.Jobs;
using MarketPulse.Api.Sources;
using MarketPulse.Tests.Helpers;
using Microsoft.Extensions.Options;

namespace MarketPulse.Tests.Demo;

public class DemoServiceTests
{
    private readonly AppDbContext _db = TestDb.Create();
    private readonly FixedClock _clock = new(new DateTime(2026, 12, 8, 12, 0, 0));

    private DemoService Create(string provider = "Fake") => new(
        _db,
        new RefreshQueue(),
        Options.Create(new DemoOptions()),
        Options.Create(new MarketDataOptions { Provider = provider, AlphaVantageApiKey = "key" }),
        _clock);

    [Fact]
    public async Task NewVisitor_GetsStarterWatchlistAndRecentAlerts()
    {
        _db.Signals.Add(new Signal { Symbol = "ZPHR", Type = "PriceMove", Date = new DateOnly(2026, 12, 7), Message = "Moved" });
        _db.Signals.Add(new Signal { Symbol = "ZPHR", Type = "NewsSpike", Date = new DateOnly(2026, 10, 1), Message = "Too old" });
        _db.SaveChanges();

        AppUser visitor = await Create().CreateVisitorAsync();

        Assert.True(DemoService.IsDemoEmail(visitor.Email));
        Assert.NotNull(visitor.SecurityStamp);
        Assert.Equal(DemoOptions.StarterTickers.Length, _db.WatchlistItems.Count(w => w.UserId == visitor.Id));
        Alert alert = Assert.Single(_db.Alerts);
        Assert.Equal(visitor.Id, alert.UserId);
    }

    [Fact]
    public async Task EachVisitorGetsTheirOwnAccount()
    {
        AppUser first = await Create().CreateVisitorAsync();
        AppUser second = await Create().CreateVisitorAsync();

        Assert.NotEqual(first.Email, second.Email);
    }

    [Fact]
    public async Task NightlyReset_RemovesOldVisitorsOnly()
    {
        var service = Create();
        await service.EnsureShowcaseAsync();
        AppUser oldVisitor = await service.CreateVisitorAsync();
        _db.Users.Add(new AppUser { Email = "real@example.com", UserName = "real@example.com" });
        _db.Alerts.Add(new Alert { UserId = oldVisitor.Id, SignalId = 1 });
        _db.SaveChanges();

        _clock.Now = _clock.Now.AddHours(5);
        AppUser newVisitor = await service.CreateVisitorAsync();
        int deleted = await service.DeleteVisitorsCreatedBeforeAsync(_clock.Now.AddHours(-1));

        Assert.Equal(1, deleted);
        Assert.DoesNotContain(_db.Users, u => u.Id == oldVisitor.Id);
        Assert.Contains(_db.Users, u => u.Id == newVisitor.Id);
        Assert.Contains(_db.Users, u => u.Email == DemoService.ShowcaseEmail);
        Assert.Contains(_db.Users, u => u.Email == "real@example.com");
        Assert.DoesNotContain(_db.Alerts, a => a.UserId == oldVisitor.Id);
        Assert.DoesNotContain(_db.WatchlistItems, w => w.UserId == oldVisitor.Id);
    }

    [Fact]
    public async Task Showcase_IsOnlyCreatedOnce()
    {
        await Create().EnsureShowcaseAsync();
        await Create().EnsureShowcaseAsync();

        Assert.Single(_db.Users);
    }

    [Fact]
    public void DemoIsOffWhenUsingRealMarketData()
    {
        Assert.False(Create(provider: "AlphaVantage").IsAvailable);
        Assert.True(Create().IsAvailable);
    }

    [Theory]
    [InlineData("2026-12-08T01:00:00", "2026-12-08T03:00:00")]
    [InlineData("2026-12-08T03:00:00", "2026-12-09T03:00:00")]
    [InlineData("2026-12-08T22:30:00", "2026-12-09T03:00:00")]
    public void ResetRunsAtTheNextResetHour(string now, string expected)
    {
        Assert.Equal(DateTime.Parse(expected), DemoResetWorker.NextRunAfter(DateTime.Parse(now), 3));
    }
}
