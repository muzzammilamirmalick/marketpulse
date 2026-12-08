using MarketPulse.Api.Data;
using MarketPulse.Api.Signals;
using MarketPulse.Tests.Helpers;

namespace MarketPulse.Tests.Signals;

public class SignalServiceTests
{
    private readonly AppDbContext _db = TestDb.Create();
    private static readonly DateTime Now = new(2026, 12, 8, 18, 0, 0);

    private SignalService CreateService() => new(_db, new FixedClock(Now));

    private void AddClose(int daysAgo, decimal close) =>
        _db.DailyPrices.Add(new DailyPrice { Symbol = "ZPHR", Date = DateOnly.FromDateTime(Now).AddDays(-daysAgo), Close = close });

    private void AddHeadline(int daysAgo, double score)
    {
        string id = Guid.NewGuid().ToString();
        _db.Articles.Add(new Article
        {
            Symbol = "ZPHR",
            Headline = id,
            Url = id,
            PublishedAtUtc = Now.Date.AddDays(-daysAgo).AddHours(10),
            HeadlineScore = new HeadlineScore { HeadlineHash = id, Headline = id, Score = score },
        });
    }

    [Fact]
    public async Task FindsPriceMove_AndDoesNotSaveItTwice()
    {
        AddClose(2, 100);
        AddClose(1, 106);
        _db.SaveChanges();

        var first = await CreateService().EvaluateAsync("ZPHR");
        var second = await CreateService().EvaluateAsync("ZPHR");

        Signal signal = Assert.Single(first);
        Assert.Equal(SignalRules.PriceMoveType, signal.Type);
        Assert.Equal(6, signal.Value, 3);
        Assert.Empty(second);
        Assert.Single(_db.Signals);
    }

    [Fact]
    public async Task FindsSentimentDropAgainstPreviousWeek()
    {
        AddHeadline(4, 0.5);
        AddHeadline(3, 0.4);
        AddHeadline(2, 0.6);
        AddHeadline(0, -0.4);
        _db.SaveChanges();

        var signals = await CreateService().EvaluateAsync("ZPHR");

        Signal drop = Assert.Single(signals, s => s.Type == SignalRules.SentimentDropType);
        Assert.Equal(DateOnly.FromDateTime(Now), drop.Date);
        Assert.Equal(0.5, drop.Baseline, 3);
    }

    [Fact]
    public async Task FindsNewsSpike()
    {
        for (int day = 1; day <= 10; day++) AddHeadline(day, 0);
        for (int i = 0; i < 6; i++) AddHeadline(0, 0);
        _db.SaveChanges();

        var signals = await CreateService().EvaluateAsync("ZPHR");

        Signal spike = Assert.Single(signals, s => s.Type == SignalRules.NewsSpikeType);
        Assert.Equal(6, spike.Value);
    }
}
