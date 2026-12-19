using FluentValidation;
using NooksApi.Dtos.Listings;

namespace NooksApi.Validators.Listings;

public class NearbyListingsQueryValidator : AbstractValidator<NearbyListingsQuery>
{
    public NearbyListingsQueryValidator()
    {
        RuleFor(x => x.Latitude).InclusiveBetween(-90, 90);
        RuleFor(x => x.Longitude).InclusiveBetween(-180, 180);
        RuleFor(x => x.RadiusKm).InclusiveBetween(0.1, 50);
        RuleFor(x => x.Category).IsInEnum().When(x => x.Category.HasValue);
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 50);
    }
}
