namespace NooksApi.Services.Auth;

public enum LoginStatus
{
    Succeeded = 0,
    InvalidCredentials = 1,
    EmailNotConfirmed = 2,
    LockedOut = 3
}

public sealed record AccountResult(Dictionary<string, string[]>? Errors = null)
{
    public static AccountResult Success { get; } = new();

    public bool Succeeded => Errors is null;

    public static AccountResult Failed(string field, string message) =>
        new(new Dictionary<string, string[]> { [field] = [message] });
}
