namespace NooksApi.Dtos.Auth;

public sealed record ForgotPasswordRequest
{
    public required string Email { get; init; }
}
