using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NooksApi.Constants;
using NooksApi.Data;
using NooksApi.Data.Entities;
using NooksApi.Dtos.Auth;
using NooksApi.Dtos.Emails;
using NooksApi.Dtos.Users;
using NooksApi.Options;
using NooksApi.Services.Email;

namespace NooksApi.Services.Auth;

public class AccountService
{
    private readonly UserManager<AppUser> _userManager;
    private readonly SignInManager<AppUser> _signInManager;
    private readonly NotificationService _notifications;
    private readonly NooksDbContext _dbContext;
    private readonly AuthSettings _settings;

    public AccountService(
        UserManager<AppUser> userManager,
        SignInManager<AppUser> signInManager,
        NotificationService notifications,
        NooksDbContext dbContext,
        IOptions<AuthSettings> settings)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _notifications = notifications;
        _dbContext = dbContext;
        _settings = settings.Value;
    }

    public async Task<AccountResult> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default)
    {
        var email = request.Email.Trim();
        var existing = await _userManager.FindByEmailAsync(email);

        if (existing is not null)
        {
            if (!existing.EmailConfirmed)
            {
                await SendConfirmationAsync(existing, cancellationToken);
            }

            return AccountResult.Success;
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
            return new AccountResult(MapErrors(result, nameof(RegisterRequest.Password)));
        }

        await SendConfirmationAsync(user, cancellationToken);

        return AccountResult.Success;
    }

    public async Task<AccountResult> ConfirmEmailAsync(ConfirmEmailRequest request)
    {
        var user = await _userManager.FindByIdAsync(request.UserId.ToString());
        var token = DecodeToken(request.Token);

        if (user is null || token is null)
        {
            return InvalidLink(nameof(ConfirmEmailRequest.Token));
        }

        var result = await _userManager.ConfirmEmailAsync(user, token);

        return result.Succeeded
            ? AccountResult.Success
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

    public async Task<AccountResult> ResetPasswordAsync(ResetPasswordRequest request)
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
            return new AccountResult(MapErrors(result, nameof(ResetPasswordRequest.NewPassword)));
        }

        if (!user.EmailConfirmed)
        {
            user.EmailConfirmed = true;
            await _userManager.UpdateAsync(user);
        }

        return AccountResult.Success;
    }

    public Task<UserLongDto?> GetProfileAsync(Guid userId, CancellationToken cancellationToken = default) =>
        _dbContext.Users
            .Where(x => x.Id == userId)
            .Select(UserLongDto.QueryProjection)
            .FirstOrDefaultAsync(cancellationToken);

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

        return $"{_settings.FrontendBaseUrl.TrimEnd('/')}{path}?userId={userId}&token={encodedToken}";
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

    private static AccountResult InvalidLink(string field) =>
        AccountResult.Failed(field, AuthConstants.InvalidLinkMessage);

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
}
