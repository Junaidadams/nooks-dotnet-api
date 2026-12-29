using FluentValidation;
using NooksApi.Constants;
using NooksApi.Dtos.Auth;

namespace NooksApi.Validators.Auth;

public class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    public RegisterRequestValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(AuthConstants.MaxEmailLength);
        RuleFor(x => x.Password).NotEmpty()
            .MinimumLength(AuthConstants.MinPasswordLength)
            .MaximumLength(AuthConstants.MaxPasswordLength);
        RuleFor(x => x.DisplayName).NotEmpty().MaximumLength(AuthConstants.MaxDisplayNameLength);
    }
}
