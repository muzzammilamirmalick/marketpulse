using MarketPulse.Api.Alerts;
using MarketPulse.Api.Data;
using MarketPulse.Tests.Helpers;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;

namespace MarketPulse.Tests.Alerts;

public class AlertServiceTests
{
    private readonly AppDbContext _db = TestDb.Create();
    private readonly Mock<IAlertEmailSender> _email = new();
    private static readonly DateTime Now = new(2026, 12, 8, 18, 0, 0);

    public AlertServiceTests()
    {
        _db.Users.AddRange(
            new AppUser { Id = "u1", Email = "one@example.com", UserName = "one@example.com" },
            new AppUser { Id = "u2", Email = "two@example.com", UserName = "two@example.com" });
        _db.WatchlistItems.Add(new WatchlistItem { UserId = "u1", Symbol = "ZPHR" });
        _db.WatchlistItems.Add(new WatchlistItem { UserId = "u2", Symbol = "QWNT" });
        _db.SaveChanges();
    }

    private AlertService CreateService(bool emailOn) => new(
        _db,
        _email.Object,
        Options.Create(new AlertOptions { SmtpHost = emailOn ? "smtp.example.com" : "", FromAddress = "alerts@example.com" }),
        new FixedClock(Now),
        NullLogger<AlertService>.Instance);

    private static Signal NewSignal(int daysAgo) => new()
    {
        Symbol = "ZPHR",
        Type = "PriceMove",
        Date = DateOnly.FromDateTime(Now).AddDays(-daysAgo),
        Message = "Price rose 5%",
    };

    [Fact]
    public async Task CreatesInAppAlertOnlyForUsersWatchingTheTicker()
    {
        int created = await CreateService(emailOn: false).CreateAlertsAsync([NewSignal(0)]);

        Assert.Equal(1, created);
        Assert.Equal("u1", _db.Alerts.Single().UserId);
        _email.Verify(e => e.SendAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task SendsEmailWhenSmtpIsConfigured()
    {
        await CreateService(emailOn: true).CreateAlertsAsync([NewSignal(0)]);

        _email.Verify(e => e.SendAsync("one@example.com", It.Is<string>(s => s.Contains("ZPHR")), It.Is<string>(b => b.Contains("Not financial advice")), It.IsAny<CancellationToken>()), Times.Once);
        Assert.True(_db.Alerts.Single().EmailSent);
    }

    [Fact]
    public async Task EmailFailure_StillSavesTheAlert()
    {
        _email.Setup(e => e.SendAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("smtp down"));

        await CreateService(emailOn: true).CreateAlertsAsync([NewSignal(0)]);

        Assert.False(_db.Alerts.Single().EmailSent);
    }

    [Fact]
    public async Task OldSignals_DoNotCreateAlerts()
    {
        int created = await CreateService(emailOn: false).CreateAlertsAsync([NewSignal(10)]);

        Assert.Equal(0, created);
    }
}
