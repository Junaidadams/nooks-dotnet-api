using NooksApi.Dtos.Common;
using NooksApi.Dtos.Listings;
using NooksApi.Extensions;
using NooksApi.Services.Listings;

namespace NooksApi.Endpoints.Listings;

public sealed class GetNearbyListingsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder endpoint)
    {
        endpoint.MapGet("/listings/nearby",
                async ([AsParameters] NearbyListingsQuery query, ListingService service, CancellationToken cancellationToken)
                    => Results.Ok(await service.GetNearbyListingsAsync(query, cancellationToken)))
            .WithValidation<NearbyListingsQuery>()
            .WithName("GetNearbyListings")
            .WithTags("Listings")
            .Produces<PagedResultDto<ListingShortDto>>();
    }
}
