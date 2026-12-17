using NooksApi.Data.Enums;

namespace NooksApi.Data.Entities;

public class Notification : BaseEntity
{
    public string RecipientName { get; private set; } = null!;
    public string RecipientEmail { get; private set; } = null!;
    public string Subject { get; private set; } = null!;
    public string Message { get; private set; } = null!;
    public EmailFormat Format { get; private set; }
    public NotificationStatus Status { get; private set; }
    public string? FailureReason { get; private set; }
    public DateTime? SentAt { get; private set; }

    public Notification() { }

    public Notification(
        string recipientName,
        string recipientEmail,
        string subject,
        string message,
        EmailFormat format = EmailFormat.PlainText
    )
    {
        RecipientName = recipientName;
        RecipientEmail = recipientEmail;
        Subject = subject;
        Message = message;
        Format = format;
        Status = NotificationStatus.Pending;
        FailureReason = null;
        SentAt = null;
    }

    public void MarkAsSent()
    {
        Status = NotificationStatus.Sent;
        FailureReason = null;
        SentAt = DateTime.UtcNow;
        IsUpdated();
    }

    public void MarkAsFailed(string reason)
    {
        Status = NotificationStatus.Failed;
        FailureReason = reason;
        IsUpdated();
    }
}