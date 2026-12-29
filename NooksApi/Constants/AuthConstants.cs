namespace NooksApi.Constants;

public static class AuthConstants
{
    public const int MinPasswordLength = 8;
    public const int MaxPasswordLength = 128;
    public const int MaxDisplayNameLength = 50;
    public const int MaxEmailLength = 254;
    public const string ConfirmEmailPath = "/verify-email";
    public const string ResetPasswordPath = "/reset-password";
    public const string LoginPath = "/login";
    public const string DefaultReturnPath = "/";
    public const string GoogleScheme = "Google";
    public const string GoogleEmailVerifiedClaim = "urn:google:email_verified";
    public const string GoogleCallbackPath = "/auth/google/callback";
    public const string ErrorQueryKey = "error";
    public const string GoogleFailedError = "google_failed";
    public const string GoogleUnverifiedEmailError = "google_unverified_email";
    public const string GoogleLockedOutError = "google_locked_out";
    public const string InvalidLinkMessage = "This link is invalid or has expired.";
}
