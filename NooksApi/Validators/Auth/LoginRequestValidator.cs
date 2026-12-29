using FluentValidation;
using NooksApi.Constants;
using NooksApi.Dtos.Auth;

namespace NooksApi.Validators.Auth;

public class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.Email).NotEmpty().MaximumLength(AuthConstants.MaxEmailLength);
        RuleFor(x => x.Password).NotEmpty().MaximumLength(AuthConstants.MaxPasswordLength);
    }
}
