using NooksApi.Dtos.Listings;
using NooksApi.Services.Listings;

namespace NooksApi.Endpoints.Listings;

public sealed class GetListingBySlugEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder endpoint)
    {
        endpoint.MapGet("/listings/{slug}",
                async (string slug, ListingService service, CancellationToken cancellationToken) =>
                {
                    var listing = await service.GetListingBySlugAsync(slug, cancellationToken);

                    return listing is null ? Results.NotFound() : Results.Ok(listing);
                })
            .WithName("GetListingBySlug")
            .WithTags("Listings")
            .Produces<ListingLongDto>()
            .Produces(StatusCodes.Status404NotFound);
    }
}
