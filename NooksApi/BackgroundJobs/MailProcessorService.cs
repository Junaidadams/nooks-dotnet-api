using NooksApi.Queues;
using NooksApi.Services.Email;

namespace NooksApi.BackgroundJobs;

public class MailProcessorService : BackgroundService
{
    private readonly OutboxChannel _channel;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<MailProcessorService> _logger;

    public MailProcessorService(
        OutboxChannel channel,
        IServiceScopeFactory scopeFactory,
        ILogger<MailProcessorService> logger
    )
    {
        _channel = channel;
        _logger = logger;
        _scopeFactory = scopeFactory;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var notificationId in _channel.ReadAllAsync(stoppingToken))
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var notificationService = scope.ServiceProvider.GetRequiredService<NotificationService>();

                await notificationService.DispatchAsync(notificationId, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Error processing queued notification {NotificationId}", notificationId);
            }
        }
    }
}
