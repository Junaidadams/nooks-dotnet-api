using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NooksApi.Data;
using NooksApi.Data.Enums;
using NooksApi.Options;
using NooksApi.Services.Email;

namespace NooksApi.BackgroundJobs;

public sealed class NotificationSweeperJob : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly NotificationSweeperSettings _emailSettings;
    private readonly ILogger<NotificationSweeperJob> _logger;

    public NotificationSweeperJob(
        IServiceScopeFactory scopeFactory,
        IOptions<NotificationSweeperSettings> emailSettings,
        ILogger<NotificationSweeperJob> logger
    )
    {
        _scopeFactory = scopeFactory;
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
        using var scope = _scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<NooksDbContext>();
        var notificationService = scope.ServiceProvider.GetRequiredService<NotificationService>();

        var now = DateTime.UtcNow;
        var queueGracePeriod = now.AddMinutes(-1);

        var notifications = await dbContext.Notifications
            .Where(n => n.Status == NotificationStatus.Pending
                        && n.CreatedAt <= queueGracePeriod
                        && (n.NextAttemptAt == null || n.NextAttemptAt <= now))
            .OrderBy(n => n.CreatedAt)
            .Take(_emailSettings.BatchSize)
            .ToListAsync(ct);

        foreach (var notification in notifications)
        {
            await notificationService.DispatchAsync(notification, ct);
        }
    }
}
