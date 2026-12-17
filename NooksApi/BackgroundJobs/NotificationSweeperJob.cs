using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NooksApi.Data;
using NooksApi.Data.Enums;
using NooksApi.Dtos.Emails;
using NooksApi.Options;
using NooksApi.Services;

namespace NooksApi.BackgroundJobs;

public sealed class NotificationSweeperJob : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IDbContextFactory<NooksDbContext> _dbContextFactory;
    private readonly NotificationSweeperSettings _emailSettings;
    private readonly ILogger<NotificationSweeperJob> _logger;

    public NotificationSweeperJob(
        IServiceScopeFactory scopeFactory,
        IDbContextFactory<NooksDbContext> dbContextFactory,
        IOptions<NotificationSweeperSettings> emailSettings,
        ILogger<NotificationSweeperJob> logger
    )
    {
        _scopeFactory = scopeFactory;
        _dbContextFactory = dbContextFactory;
        _emailSettings = emailSettings.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromMinutes(Math.Max(1, _emailSettings.SweepIntervalMinutes));
        using var timer = new PeriodicTimer(interval);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessPendingNotificationsAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Error while processing pending notifications");
            }

            try
            {
                await timer.WaitForNextTickAsync(stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    private async Task ProcessPendingNotificationsAsync(CancellationToken ct)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(ct);

        var notifications = await dbContext.Notifications
            .Where(n => n.Status == NotificationStatus.Pending)
            .OrderBy(n => n.CreatedAt)
            .Take(_emailSettings.BatchSize)
            .ToListAsync(ct);

        if (notifications.Count == 0)
        {
            return;
        }

        using var scope = _scopeFactory.CreateScope();
        var emailService = scope.ServiceProvider.GetRequiredService<ResendEmailService>();

        foreach (var notification in notifications)
        {
            try
            {
                await emailService.SendEmailAsync(new SendEmailDto()
                {
                    Name = notification.RecipientName,
                    Email = notification.RecipientEmail,
                    Subject = notification.Subject,
                    Message = notification.Message,
                    Format = notification.Format
                }, ct);

                notification.MarkAsSent();
            }
            catch (Exception exception)
            {
                notification.MarkAsFailed(exception.Message);
                _logger.LogError(exception,
                    "Failed to send notification {NotificationUniqueId} to {Email}",
                    notification.UniqueId, notification.RecipientEmail);
            }
        }

        dbContext.Notifications.UpdateRange(notifications);
        await dbContext.SaveChangesAsync(ct);
    }
}