using FluentValidation;
using NooksApi.Constants;
using NooksApi.Dtos.Auth;

namespace NooksApi.Validators.Auth;

public class ResetPasswordRequestValidator : AbstractValidator<ResetPasswordRequest>
{
    public ResetPasswordRequestValidator()
    {
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.Token).NotEmpty();
        RuleFor(x => x.NewPassword).NotEmpty()
            .MinimumLength(AuthConstants.MinPasswordLength)
            .MaximumLength(AuthConstants.MaxPasswordLength);
    }
}
