using System.Net;
using NooksApi.Data.Enums;
using NooksApi.Dtos.Emails;

namespace NooksApi.Services.Email;

public static class AuthEmailTemplates
{
    public static SendEmailDto ConfirmEmail(string name, string email, string link) => new()
    {
        Name = name,
        Email = email,
        Subject = "Confirm your email for Nooks",
        Format = EmailFormat.Html,
        Message = Layout(
            name,
            "Thanks for joining Nooks. Please confirm your email address to finish creating your account.",
            "Confirm email",
            link,
            "If you didn't create a Nooks account you can ignore this email.")
    };

    public static SendEmailDto ResetPassword(string name, string email, string link) => new()
    {
        Name = name,
        Email = email,
        Subject = "Reset your Nooks password",
        Format = EmailFormat.Html,
        Message = Layout(
            name,
            "We received a request to reset your Nooks password. Use the button below to choose a new one.",
            "Reset password",
            link,
            "If you didn't ask for this you can ignore this email and your password will stay the same.")
    };

    private static string Layout(string name, string intro, string buttonText, string link, string outro)
    {
        var encodedLink = WebUtility.HtmlEncode(link);

        return $"""
            <div style="font-family: Arial, sans-serif; color: #1e2749; max-width: 480px; margin: 0 auto; padding: 24px;">
              <p>Hi {WebUtility.HtmlEncode(name)},</p>
              <p>{intro}</p>
              <p><a href="{encodedLink}" style="display: inline-block; background: #273469; color: #FAFAFF; padding: 12px 20px; text-decoration: none; border-radius: 4px;">{buttonText}</a></p>
              <p>Or copy this link into your browser:<br><a href="{encodedLink}">{encodedLink}</a></p>
              <p>{outro}</p>
            </div>
            """;
    }
}
