using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using NooksApi.Constants;
using NooksApi.Data.Entities;
using NooksApi.Options;

namespace NooksApi.Services.Auth;

public class ExternalLoginService
{
    private readonly UserManager<AppUser> _userManager;
    private readonly SignInManager<AppUser> _signInManager;
    private readonly IAuthenticationSchemeProvider _schemes;
    private readonly AuthSettings _settings;

    public ExternalLoginService(
        UserManager<AppUser> userManager,
        SignInManager<AppUser> signInManager,
        IAuthenticationSchemeProvider schemes,
        IOptions<AuthSettings> settings)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _schemes = schemes;
        _settings = settings.Value;
    }

    public async Task<AuthenticationProperties?> CreateGoogleChallengeAsync(string? returnUrl)
    {
        var scheme = await _schemes.GetSchemeAsync(AuthConstants.GoogleScheme);

        if (scheme is null)
        {
            return null;
        }

        var callback = $"{AuthConstants.GoogleCallbackPath}?returnUrl={Uri.EscapeDataString(ReturnPath.Sanitize(returnUrl))}";

        return _signInManager.ConfigureExternalAuthenticationProperties(AuthConstants.GoogleScheme, callback);
    }

    public async Task<string> CompleteGoogleLoginAsync(string? returnUrl)
    {
        var info = await _signInManager.GetExternalLoginInfoAsync();

        if (info is null)
        {
            return BuildLoginErrorUrl(AuthConstants.GoogleFailedError);
        }

        var result = await ResolveUserAsync(info);

        await _signInManager.Context.SignOutAsync(IdentityConstants.ExternalScheme);

        if (result.Status != ExternalLoginStatus.Succeeded)
        {
            return BuildLoginErrorUrl(ToErrorCode(result.Status));
        }

        await _signInManager.SignInAsync(result.User!, isPersistent: true);

        return $"{FrontendBaseUrl}{ReturnPath.Sanitize(returnUrl)}";
    }

    public async Task<ExternalLoginResult> ResolveUserAsync(ExternalLoginInfo info)
    {
        var linked = await _userManager.FindByLoginAsync(info.LoginProvider, info.ProviderKey);

        if (linked is not null)
        {
            return await EnsureNotLockedOutAsync(linked);
        }

        var email = info.Principal.FindFirstValue(ClaimTypes.Email);
        var emailVerified = string.Equals(
            info.Principal.FindFirstValue(AuthConstants.GoogleEmailVerifiedClaim),
            bool.TrueString,
            StringComparison.OrdinalIgnoreCase);

        if (string.IsNullOrWhiteSpace(email) || !emailVerified)
        {
            return new ExternalLoginResult(ExternalLoginStatus.EmailNotVerified);
        }

        var existing = await _userManager.FindByEmailAsync(email);

        var user = existing is null
            ? await CreateUserAsync(info, email)
            : await LinkExistingUserAsync(existing);

        if (user is null)
        {
            return new ExternalLoginResult(ExternalLoginStatus.EmailNotVerified);
        }

        var added = await _userManager.AddLoginAsync(user, info);

        return added.Succeeded
            ? await EnsureNotLockedOutAsync(user)
            : new ExternalLoginResult(ExternalLoginStatus.EmailNotVerified);
    }

    private string FrontendBaseUrl => _settings.FrontendBaseUrl.TrimEnd('/');

    private string BuildLoginErrorUrl(string error) =>
        $"{FrontendBaseUrl}{AuthConstants.LoginPath}?{AuthConstants.ErrorQueryKey}={error}";

    private static string ToErrorCode(ExternalLoginStatus status) => status switch
    {
        ExternalLoginStatus.EmailNotVerified => AuthConstants.GoogleUnverifiedEmailError,
        ExternalLoginStatus.LockedOut => AuthConstants.GoogleLockedOutError,
        _ => AuthConstants.GoogleFailedError
    };

    private async Task<AppUser?> CreateUserAsync(ExternalLoginInfo info, string email)
    {
        var name = info.Principal.FindFirstValue(ClaimTypes.Name)?.Trim();

        var user = new AppUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            DisplayName = string.IsNullOrEmpty(name) ? null : Truncate(name, AuthConstants.MaxDisplayNameLength)
        };

        var created = await _userManager.CreateAsync(user);

        return created.Succeeded ? user : null;
    }

    private async Task<AppUser> LinkExistingUserAsync(AppUser user)
    {
        if (user.EmailConfirmed)
        {
            return user;
        }

        if (await _userManager.HasPasswordAsync(user))
        {
            await _userManager.RemovePasswordAsync(user);
        }

        user.EmailConfirmed = true;
        await _userManager.UpdateAsync(user);
        await _userManager.UpdateSecurityStampAsync(user);

        return user;
    }

    private async Task<ExternalLoginResult> EnsureNotLockedOutAsync(AppUser user) =>
        await _userManager.IsLockedOutAsync(user)
            ? new ExternalLoginResult(ExternalLoginStatus.LockedOut)
            : new ExternalLoginResult(ExternalLoginStatus.Succeeded, user);

    private static string Truncate(string value, int maxLength) =>
        value.Length <= maxLength ? value : value[..maxLength];
}
