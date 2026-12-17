using NooksApi.Constants.Email;
using NooksApi.Data.Enums;
using NooksApi.Dtos.Emails;
using Resend;

namespace NooksApi.Services.Email;

public class ResendEmailService
{
    private readonly IResend _resend;

    public ResendEmailService(IResend resend)
    {
        _resend = resend;
    }

    public async Task SendEmailAsync(SendEmailDto dto, string idempotencyKey, CancellationToken ct = default)
    {
        var message = new EmailMessage();
        message.From = $"{EmailConstants.FromName} <{EmailConstants.FromAddress}>";
        message.To.Add(EmailAddress.Parse($"{dto.Name} <{dto.Email}>"));
        message.Subject = dto.Subject;

        if (dto.Format == EmailFormat.Html)
        {
            message.HtmlBody = dto.Message;
        }
        else
        {
            message.TextBody = dto.Message;
        }
            
        await _resend.EmailSendAsync(idempotencyKey, message, ct);
    }
}