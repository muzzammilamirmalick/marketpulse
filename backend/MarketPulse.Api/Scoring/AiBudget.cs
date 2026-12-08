namespace MarketPulse.Api.Scoring;

// Caps how many Claude calls the whole app can make in one hour.
// This protects the API key owner's bill when many demo visitors show up at once.
public class AiBudget(int maxCallsPerHour, TimeProvider clock)
{
    private readonly object _lock = new();
    private DateTime _windowStartUtc = DateTime.MinValue;
    private int _used;

    public int MaxCallsPerHour => maxCallsPerHour;

    // Returns true and counts the call if there is budget left this hour.
    public bool TryUse()
    {
        // The background job and web requests can ask at the same time, so take turns.
        lock (_lock)
        {
            StartNewHourIfDue();
            if (_used >= maxCallsPerHour)
            {
                return false;
            }
            _used++;
            return true;
        }
    }

    public int Remaining
    {
        get
        {
            lock (_lock)
            {
                StartNewHourIfDue();
                return maxCallsPerHour - _used;
            }
        }
    }

    private void StartNewHourIfDue()
    {
        DateTime now = clock.GetUtcNow().UtcDateTime;
        if (now - _windowStartUtc >= TimeSpan.FromHours(1))
        {
            _windowStartUtc = now;
            _used = 0;
        }
    }
}
