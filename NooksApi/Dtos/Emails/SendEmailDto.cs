

using NooksApi.Data.Enums;

namespace NooksApi.Dtos.Emails;

public record SendEmailDto
{
    public required string Name { get; init; }
    public required string Email { get; init; }
    public required string Subject { get; init; }
    public required string Message { get; init; }
    public EmailFormat Format { get; init; } = EmailFormat.PlainText;
}