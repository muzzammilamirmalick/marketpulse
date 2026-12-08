namespace MarketPulse.Api.Sources;

// Thrown when the provider says we have used up our quota.
public class ProviderLimitException(string message) : Exception(message);

// Sends provider calls one at a time with a gap between them, and retries
// with a growing wait when a call fails. Free API tiers block you fast otherwise.
public class ProviderThrottle
{
    public const int MaxAttempts = 3;

    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly TimeSpan _gap;
    private readonly Func<TimeSpan, CancellationToken, Task> _delay;
    private readonly ILogger<ProviderThrottle> _logger;
    private DateTime _lastCallUtc = DateTime.MinValue;

    public ProviderThrottle(
        TimeSpan gap,
        ILogger<ProviderThrottle> logger,
        Func<TimeSpan, CancellationToken, Task>? delay = null)
    {
        _gap = gap;
        _logger = logger;
        // Tests pass a fake delay so they do not have to wait for real.
        _delay = delay ?? Task.Delay;
    }

    public async Task<T> RunAsync<T>(Func<Task<T>> call, CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            for (int attempt = 1; ; attempt++)
            {
                await WaitForGapAsync(cancellationToken);
                try
                {
                    return await call();
                }
                catch (Exception ex) when (IsRetryable(ex) && attempt < MaxAttempts)
                {
                    TimeSpan backoff = BackoffFor(attempt);
                    _logger.LogWarning("Provider call failed (attempt {Attempt}): {Reason}. Retrying in {Seconds}s",
                        attempt, ex.Message, backoff.TotalSeconds);
                    await _delay(backoff, cancellationToken);
                }
            }
        }
        finally
        {
            _gate.Release();
        }
    }

    // 2s, 4s, 8s and so on.
    public static TimeSpan BackoffFor(int attempt) => TimeSpan.FromSeconds(Math.Pow(2, attempt));

    private async Task WaitForGapAsync(CancellationToken cancellationToken)
    {
        TimeSpan sinceLast = DateTime.UtcNow - _lastCallUtc;
        if (sinceLast < _gap)
        {
            await _delay(_gap - sinceLast, cancellationToken);
        }
        _lastCallUtc = DateTime.UtcNow;
    }

    private static bool IsRetryable(Exception ex) => ex is HttpRequestException or ProviderLimitException;
}
