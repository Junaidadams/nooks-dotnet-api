namespace NooksApi.Dtos.Auth;

public sealed record ConfirmEmailRequest
{
    public required Guid UserId { get; init; }
    public required string Token { get; init; }
}
