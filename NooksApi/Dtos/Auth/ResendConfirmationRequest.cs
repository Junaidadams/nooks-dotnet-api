namespace NooksApi.Dtos.Auth;

public sealed record ResendConfirmationRequest
{
    public required string Email { get; init; }
}
