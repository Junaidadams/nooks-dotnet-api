namespace NooksApi.Data.Enums;

public enum LoginStatus
{
    Succeeded = 0,
    InvalidCredentials = 1,
    EmailNotConfirmed = 2,
    LockedOut = 3
}
