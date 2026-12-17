using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NooksApi.Data;
using NooksApi.Data.Entities;
using NooksApi.Data.Enums;
using NooksApi.Dtos.Emails;
using NooksApi.Options;
using NooksApi.Queues;

namespace NooksApi.Services.Email;

public class NotificationService
{
    private readonly NooksDbContext _dbContext;
    private readonly OutboxChannel _channel;
    private readonly ResendEmailService _emailService;
    private readonly NotificationSweeperSettings _settings;
    private readonly ILogger<NotificationService> _logger;

    public NotificationService(
        NooksDbContext dbContext,
        OutboxChannel channel,
        ResendEmailService emailService,
        IOptions<NotificationSweeperSettings> settings,
        ILogger<NotificationService> logger
    )
    {
        _dbContext = dbContext;
        _channel = channel;
        _emailService = emailService;
        _settings = settings.Value;
        _logger = logger;
    }

    public async Task QueueAsync(SendEmailDto dto, CancellationToken cancellationToken = default)
    {
        var notification = Add(dto);
        await _dbContext.SaveChangesAsync(cancellationToken);
        await EnqueueAsync(notification.Id, cancellationToken);
    }

    public Notification Add(SendEmailDto dto)
    {
        var notification = new Notification(dto.Name, dto.Email, dto.Subject, dto.Message, dto.Format);
        _dbContext.Notifications.Add(notification);

        return notification;
    }

    public ValueTask EnqueueAsync(Guid notificationId, CancellationToken cancellationToken = default)
        => _channel.EnqueueAsync(notificationId, cancellationToken);

    public async Task DispatchAsync(Guid notificationId, CancellationToken cancellationToken = default)
    {
        var notification = await _dbContext.Notifications
            .FirstOrDefaultAsync(x => x.Id == notificationId, cancellationToken);

        if (notification is null)
        {
            _logger.LogWarning("Could not find notification {NotificationId} to send", notificationId);
            return;
        }

        await DispatchAsync(notification, cancellationToken);
    }

    public async Task DispatchAsync(Notification notification, CancellationToken cancellationToken = default)
    {
        if (notification.Status != NotificationStatus.Pending)
        {
            return;
        }

        try
        {
            await _emailService.SendEmailAsync(new SendEmailDto
            {
                Name = notification.RecipientName,
                Email = notification.RecipientEmail,
                Subject = notification.Subject,
                Message = notification.Message,
                Format = notification.Format
            }, notification.UniqueId.ToString(), cancellationToken);

            notification.MarkAsSent();
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            notification.MarkAsFailed(exception.Message, _settings.MaxAttempts);
            _logger.LogError(exception,
                "Failed to send notification {NotificationUniqueId} to {Email} (attempt {AttemptCount})",
                notification.UniqueId, notification.RecipientEmail, notification.AttemptCount);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
