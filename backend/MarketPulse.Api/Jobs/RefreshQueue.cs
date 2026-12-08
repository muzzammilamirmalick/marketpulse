using System.Threading.Channels;

namespace MarketPulse.Api.Jobs;

// Lets the API ask the background job to refresh one ticker now,
// for example right after a user adds it to their watchlist.
public class RefreshQueue
{
    private readonly Channel<string> _channel = Channel.CreateUnbounded<string>();

    public void Enqueue(string symbol) => _channel.Writer.TryWrite(symbol);

    public ValueTask<string> DequeueAsync(CancellationToken cancellationToken) =>
        _channel.Reader.ReadAsync(cancellationToken);
}
