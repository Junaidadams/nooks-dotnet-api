using NooksApi.Data.Entities;

namespace NooksApi.Services.Auth;

public enum ExternalLoginStatus
{
    Succeeded = 0,
    EmailNotVerified = 1,
    LockedOut = 2
}

public sealed record ExternalLoginResult(ExternalLoginStatus Status, AppUser? User = null);
