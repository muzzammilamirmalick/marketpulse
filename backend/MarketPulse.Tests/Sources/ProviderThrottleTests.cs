using MarketPulse.Api.Sources;
using Microsoft.Extensions.Logging.Abstractions;

namespace MarketPulse.Tests.Sources;

public class ProviderThrottleTests
{
    private readonly List<TimeSpan> _waits = [];

    private ProviderThrottle CreateThrottle(TimeSpan gap) =>
        new(gap, NullLogger<ProviderThrottle>.Instance, (wait, _) =>
        {
            _waits.Add(wait);
            return Task.CompletedTask;
        });

    [Fact]
    public async Task RetriesAfterFailure_ThenReturnsResult()
    {
        var throttle = CreateThrottle(TimeSpan.Zero);
        int calls = 0;

        int result = await throttle.RunAsync(() =>
        {
            calls++;
            if (calls == 1) throw new HttpRequestException("boom");
            return Task.FromResult(7);
        });

        Assert.Equal(7, result);
        Assert.Equal(2, calls);
        Assert.Contains(TimeSpan.FromSeconds(2), _waits);
    }

    [Fact]
    public async Task GivesUpAfterMaxAttempts()
    {
        var throttle = CreateThrottle(TimeSpan.Zero);
        int calls = 0;

        await Assert.ThrowsAsync<ProviderLimitException>(() => throttle.RunAsync<int>(() =>
        {
            calls++;
            throw new ProviderLimitException("limit");
        }));

        Assert.Equal(ProviderThrottle.MaxAttempts, calls);
    }

    [Fact]
    public async Task DoesNotRetryProgrammingErrors()
    {
        var throttle = CreateThrottle(TimeSpan.Zero);
        int calls = 0;

        await Assert.ThrowsAsync<InvalidOperationException>(() => throttle.RunAsync<int>(() =>
        {
            calls++;
            throw new InvalidOperationException();
        }));

        Assert.Equal(1, calls);
    }

    [Fact]
    public async Task WaitsBetweenBackToBackCalls()
    {
        var throttle = CreateThrottle(TimeSpan.FromSeconds(12));

        await throttle.RunAsync(() => Task.FromResult(1));
        await throttle.RunAsync(() => Task.FromResult(2));

        Assert.Single(_waits);
        Assert.True(_waits[0] > TimeSpan.FromSeconds(11));
    }

    [Theory]
    [InlineData(1, 2)]
    [InlineData(2, 4)]
    [InlineData(3, 8)]
    public void BackoffDoublesEachAttempt(int attempt, int expectedSeconds)
    {
        Assert.Equal(TimeSpan.FromSeconds(expectedSeconds), ProviderThrottle.BackoffFor(attempt));
    }
}
