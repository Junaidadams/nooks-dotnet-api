using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NooksApi.Constants;
using NooksApi.Data;
using NooksApi.Data.Entities;
using NooksApi.Data.Enums;
using NooksApi.Dtos.Auth;
using NooksApi.Dtos.Users;
using NooksApi.Helpers;
using NooksApi.Options;
using NooksApi.Services.Email;

namespace NooksApi.Services.Auth;

public class AuthService
{
    private readonly UserManager<AppUser> _userManager;
    private readonly SignInManager<AppUser> _signInManager;
    private readonly NotificationService _notifications;
    private readonly NooksDbContext _dbContext;
    private readonly IAuthenticationSchemeProvider _schemes;
    private readonly AuthSettings _settings;

    public AuthService(
        UserManager<AppUser> userManager,
        SignInManager<AppUser> signInManager,
        NotificationService notifications,
        NooksDbContext dbContext,
        IAuthenticationSchemeProvider schemes,
        IOptions<AuthSettings> settings)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _notifications = notifications;
        _dbContext = dbContext;
        _schemes = schemes;
        _settings = settings.Value;
    }

    public async Task<AccountResultDto> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default)
    {
        var email = request.Email.Trim();
        var existing = await _userManager.FindByEmailAsync(email);

        if (existing is not null)
        {
            if (!existing.EmailConfirmed)
            {
                await SendConfirmationAsync(existing, cancellationToken);
            }

            return AccountResultDto.Success;
        }

        var user = new AppUser
        {
            UserName = email,
            Email = email,
            DisplayName = request.DisplayName.Trim()
        };

        var result = await _userManager.CreateAsync(user, request.Password);

        if (!result.Succeeded)
        {
            return new AccountResultDto(MapErrors(result, nameof(RegisterRequest.Password)));
        }

        await SendConfirmationAsync(user, cancellationToken);

        return AccountResultDto.Success;
    }

    public async Task<AccountResultDto> ConfirmEmailAsync(ConfirmEmailRequest request)
    {
        var user = await _userManager.FindByIdAsync(request.UserId.ToString());
        var token = DecodeToken(request.Token);

        if (user is null || token is null)
        {
            return InvalidLink(nameof(ConfirmEmailRequest.Token));
        }

        var result = await _userManager.ConfirmEmailAsync(user, token);

        return result.Succeeded
            ? AccountResultDto.Success
            : InvalidLink(nameof(ConfirmEmailRequest.Token));
    }

    public async Task ResendConfirmationAsync(string email, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByEmailAsync(email.Trim());

        if (user is null || user.EmailConfirmed)
        {
            return;
        }

        await SendConfirmationAsync(user, cancellationToken);
    }

    public async Task<LoginStatus> LoginAsync(LoginRequest request)
    {
        var user = await _userManager.FindByEmailAsync(request.Email.Trim());

        if (user is null)
        {
            return LoginStatus.InvalidCredentials;
        }

        var result = await _signInManager.PasswordSignInAsync(user, request.Password, isPersistent: true, lockoutOnFailure: true);

        if (result.Succeeded)
        {
            return LoginStatus.Succeeded;
        }

        if (result.IsLockedOut)
        {
            return LoginStatus.LockedOut;
        }

        return result.IsNotAllowed ? LoginStatus.EmailNotConfirmed : LoginStatus.InvalidCredentials;
    }

    public Task LogoutAsync() => _signInManager.SignOutAsync();

    public async Task ForgotPasswordAsync(string email, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByEmailAsync(email.Trim());

        if (user is null)
        {
            return;
        }

        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
        var link = BuildLink(AuthConstants.ResetPasswordPath, user.Id, token);

        await _notifications.QueueAsync(
            AuthEmailTemplates.ResetPassword(DisplayNameOrEmail(user), user.Email!, link),
            cancellationToken);
    }

    public async Task<AccountResultDto> ResetPasswordAsync(ResetPasswordRequest request)
    {
        var user = await _userManager.FindByIdAsync(request.UserId.ToString());
        var token = DecodeToken(request.Token);

        if (user is null || token is null)
        {
            return InvalidLink(nameof(ResetPasswordRequest.Token));
        }

        var result = await _userManager.ResetPasswordAsync(user, token, request.NewPassword);

        if (!result.Succeeded)
        {
            return new AccountResultDto(MapErrors(result, nameof(ResetPasswordRequest.NewPassword)));
        }

        if (!user.EmailConfirmed)
        {
            user.EmailConfirmed = true;
            await _userManager.UpdateAsync(user);
        }

        return AccountResultDto.Success;
    }

    public Task<UserLongDto?> GetProfileAsync(Guid userId, CancellationToken cancellationToken = default) =>
        _dbContext.Users
            .Where(x => x.Id == userId)
            .Select(UserLongDto.QueryProjection)
            .FirstOrDefaultAsync(cancellationToken);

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

        var result = await ResolveGoogleUserAsync(info);

        await _signInManager.Context.SignOutAsync(IdentityConstants.ExternalScheme);

        if (result.Status != ExternalLoginStatus.Succeeded)
        {
            return BuildLoginErrorUrl(ToGoogleErrorCode(result.Status));
        }

        await _signInManager.SignInAsync(result.User!, isPersistent: true);

        return $"{FrontendBaseUrl}{ReturnPath.Sanitize(returnUrl)}";
    }

    public async Task<ExternalLoginResultDto> ResolveGoogleUserAsync(ExternalLoginInfo info)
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
            return new ExternalLoginResultDto(ExternalLoginStatus.EmailNotVerified);
        }

        var existing = await _userManager.FindByEmailAsync(email);

        var user = existing is null
            ? await CreateUserFromGoogleAsync(info, email)
            : await LinkGoogleToExistingUserAsync(existing);

        if (user is null)
        {
            return new ExternalLoginResultDto(ExternalLoginStatus.EmailNotVerified);
        }

        var added = await _userManager.AddLoginAsync(user, info);

        return added.Succeeded
            ? await EnsureNotLockedOutAsync(user)
            : new ExternalLoginResultDto(ExternalLoginStatus.EmailNotVerified);
    }

    private async Task SendConfirmationAsync(AppUser user, CancellationToken cancellationToken)
    {
        var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
        var link = BuildLink(AuthConstants.ConfirmEmailPath, user.Id, token);

        await _notifications.QueueAsync(
            AuthEmailTemplates.ConfirmEmail(DisplayNameOrEmail(user), user.Email!, link),
            cancellationToken);
    }

    private string BuildLink(string path, Guid userId, string token)
    {
        var encodedToken = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));

        return $"{FrontendBaseUrl}{path}?userId={userId}&token={encodedToken}";
    }

    private static string? DecodeToken(string encodedToken)
    {
        try
        {
            return Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(encodedToken));
        }
        catch (FormatException)
        {
            return null;
        }
    }

    private static string DisplayNameOrEmail(AppUser user) => user.DisplayName ?? user.Email!;

    private static AccountResultDto InvalidLink(string field) =>
        AccountResultDto.Failed(field, AuthConstants.InvalidLinkMessage);

    private static Dictionary<string, string[]> MapErrors(IdentityResult result, string passwordField) =>
        result.Errors
            .GroupBy(error => error.Code switch
            {
                "InvalidToken" => nameof(ConfirmEmailRequest.Token),
                var code when code.StartsWith("Password", StringComparison.Ordinal) => passwordField,
                var code when code.Contains("Email", StringComparison.Ordinal) => nameof(RegisterRequest.Email),
                _ => string.Empty
            })
            .ToDictionary(group => group.Key, group => group.Select(error => error.Description).ToArray());

    private string FrontendBaseUrl => _settings.FrontendBaseUrl.TrimEnd('/');

        private string BuildLoginErrorUrl(string error) =>
        $"{FrontendBaseUrl}{AuthConstants.LoginPath}?{AuthConstants.ErrorQueryKey}={error}";

    private static string ToGoogleErrorCode(ExternalLoginStatus status) => status switch
    {
        ExternalLoginStatus.EmailNotVerified => AuthConstants.GoogleUnverifiedEmailError,
        ExternalLoginStatus.LockedOut => AuthConstants.GoogleLockedOutError,
        _ => AuthConstants.GoogleFailedError
    };

    private async Task<AppUser?> CreateUserFromGoogleAsync(ExternalLoginInfo info, string email)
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

    private async Task<AppUser> LinkGoogleToExistingUserAsync(AppUser user)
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

    private async Task<ExternalLoginResultDto> EnsureNotLockedOutAsync(AppUser user) =>
        await _userManager.IsLockedOutAsync(user)
            ? new ExternalLoginResultDto(ExternalLoginStatus.LockedOut)
            : new ExternalLoginResultDto(ExternalLoginStatus.Succeeded, user);

    private static string Truncate(string value, int maxLength) =>
        value.Length <= maxLength ? value : value[..maxLength];
}
