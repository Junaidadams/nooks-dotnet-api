using FluentValidation;
using NooksApi.Constants;
using NooksApi.Dtos.Auth;

namespace NooksApi.Validators.Auth;

public class ResendConfirmationRequestValidator : AbstractValidator<ResendConfirmationRequest>
{
    public ResendConfirmationRequestValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(AuthConstants.MaxEmailLength);
    }
}
