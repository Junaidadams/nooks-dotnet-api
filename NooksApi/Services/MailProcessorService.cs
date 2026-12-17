using Microsoft.EntityFrameworkCore;
using NooksApi.Data;
using NooksApi.Dtos.Emails;
using NooksApi.Queues;

namespace NooksApi.Services;

public class MailProcessorService : BackgroundService
{
    private readonly IDbContextFactory<NooksDbContext> _dbContextFactory;
    private readonly OutboxChannel _channel;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<MailProcessorService> _logger;

    public MailProcessorService(
        IDbContextFactory<NooksDbContext> dbContextFactory,
        OutboxChannel channel,
        IServiceScopeFactory scopeFactory,
        ILogger<MailProcessorService> logger
    )
    {
        _dbContextFactory = dbContextFactory;
        _channel = channel;
        _logger = logger;
        _scopeFactory = scopeFactory;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync(stoppingToken);
        var queuedMails = _channel.ReadAllAsync(stoppingToken);
            
        await foreach (var queuedMail in queuedMails)
        {
            using var scope = _scopeFactory.CreateScope();
            var mailService = scope.ServiceProvider.GetRequiredService<ResendEmailService>();
            var mail = await dbContext.Notifications.FirstOrDefaultAsync(x => x.Id == queuedMail.Id, stoppingToken);

            if (mail == null)
            {
                // _logger.LogWarning(
                //     $"Could not send notification {queuedMail.Id}"
                // );
                
                return;
            }

            try
            {
                await mailService.SendEmailAsync(new SendEmailDto
                {
                    Name = mail.RecipientName,
                    Email = mail.RecipientEmail,
                    Subject = mail.Subject,
                    Message = mail.Message,
                    Format = mail.Format
                }, stoppingToken);
                
                mail.MarkAsSent();
            }
            catch (Exception exception)
            {
               _logger.LogError(
                   exception,
                   "Error sending mail"
                );
            }

        }
    }
}