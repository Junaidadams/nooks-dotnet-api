using NooksApi.Dtos.Listings;
using NooksApi.Services.Listings;

namespace NooksApi.Endpoints.Listings;

public sealed class GetAllListingsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder endpoint)
    {
        endpoint.MapGet("/listings",
                async (ListingService service, CancellationToken cancellationToken)
                    => Results.Ok(await service.GetAllListingsAsync(cancellationToken)))
            .WithName("GetAllListings")
            .WithTags("Listings")
            .Produces<List<ListingShortDto>>();
    }
}