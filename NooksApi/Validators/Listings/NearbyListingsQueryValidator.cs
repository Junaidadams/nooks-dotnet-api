using FluentValidation;
using NooksApi.Constants;
using NooksApi.Dtos.Listings;

namespace NooksApi.Validators.Listings;

public class NearbyListingsQueryValidator : AbstractValidator<NearbyListingsQuery>
{
    public NearbyListingsQueryValidator()
    {
        RuleFor(x => x.Latitude).InclusiveBetween(-90, 90);
        RuleFor(x => x.Longitude).InclusiveBetween(-180, 180);
        RuleFor(x => x.RadiusKm).InclusiveBetween(LocationConstants.MinRadiusKm, LocationConstants.MaxRadiusKm);
        RuleFor(x => x.Category).IsInEnum().When(x => x.Category.HasValue);
        RuleFor(x => x.Page).GreaterThanOrEqualTo(PaginationConstants.FirstPage);
        RuleFor(x => x.PageSize).InclusiveBetween(PaginationConstants.MinPageSize, PaginationConstants.MaxPageSize);
    }
}
