using System.Threading.Channels;
using NooksApi.Dtos.Emails;

namespace NooksApi.Queues;

public sealed class OutboxChannel
{
    private const int Capacity = 500;

    private readonly Channel<OutboxMailRequest> _channel = Channel.CreateBounded<OutboxMailRequest>(new BoundedChannelOptions(Capacity)
    {
        FullMode = BoundedChannelFullMode.Wait,
        SingleReader = true,
        SingleWriter = false
    });

    public ValueTask EnqueueAsync(OutboxMailRequest mailRequest, CancellationToken cancellationToken = default) 
        => _channel.Writer.WriteAsync(mailRequest, cancellationToken);
    

    public IAsyncEnumerable<OutboxMailRequest> ReadAllAsync(CancellationToken cancellationToken = default)
        => _channel.Reader.ReadAllAsync(cancellationToken);
    

    public void Complete() => _channel.Writer.TryComplete();

    public sealed class OutboxMailRequest
    {
        public OutboxMailRequest(Guid uniqueId)
        {
            Id = uniqueId;
        }
        
        public Guid Id { get; }
    }
}

