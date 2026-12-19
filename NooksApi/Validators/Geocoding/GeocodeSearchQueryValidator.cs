using FluentValidation;
using NooksApi.Dtos.Geocoding;

namespace NooksApi.Validators.Geocoding;

public class GeocodeSearchQueryValidator : AbstractValidator<GeocodeSearchQuery>
{
    public GeocodeSearchQueryValidator()
    {
        RuleFor(x => x.Q).NotEmpty().MinimumLength(3).MaximumLength(200);
    }
}
