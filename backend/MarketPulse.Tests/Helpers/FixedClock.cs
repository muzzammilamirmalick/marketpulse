namespace MarketPulse.Tests.Helpers;

// A clock that always returns the same time, so date logic is easy to test.
public class FixedClock(DateTime utcNow) : TimeProvider
{
    public DateTime Now { get; set; } = DateTime.SpecifyKind(utcNow, DateTimeKind.Utc);

    public override DateTimeOffset GetUtcNow() => new(Now);
}
