using FluentValidation;
using NooksApi.Constants;
using NooksApi.Dtos.Auth;

namespace NooksApi.Validators.Auth;

public class ForgotPasswordRequestValidator : AbstractValidator<ForgotPasswordRequest>
{
    public ForgotPasswordRequestValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(AuthConstants.MaxEmailLength);
    }
}
