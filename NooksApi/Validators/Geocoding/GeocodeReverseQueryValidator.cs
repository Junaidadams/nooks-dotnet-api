using FluentValidation;
using NooksApi.Dtos.Geocoding;

namespace NooksApi.Validators.Geocoding;

public class GeocodeReverseQueryValidator : AbstractValidator<GeocodeReverseQuery>
{
    public GeocodeReverseQueryValidator()
    {
        RuleFor(x => x.Latitude).InclusiveBetween(-90, 90);
        RuleFor(x => x.Longitude).InclusiveBetween(-180, 180);
    }
}
