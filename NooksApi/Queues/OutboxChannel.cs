using System.Threading.Channels;

namespace NooksApi.Queues;

public sealed class OutboxChannel
{
    private const int Capacity = 500;

    private readonly Channel<Guid> _channel = Channel.CreateBounded<Guid>(new BoundedChannelOptions(Capacity)
    {
        FullMode = BoundedChannelFullMode.Wait,
        SingleReader = true,
        SingleWriter = false
    });

    public ValueTask EnqueueAsync(Guid notificationId, CancellationToken cancellationToken = default)
        => _channel.Writer.WriteAsync(notificationId, cancellationToken);

    public IAsyncEnumerable<Guid> ReadAllAsync(CancellationToken cancellationToken = default)
        => _channel.Reader.ReadAllAsync(cancellationToken);

    public void Complete() => _channel.Writer.TryComplete();
}
