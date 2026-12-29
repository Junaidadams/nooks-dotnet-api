using NooksApi.Dtos.Common;
using NooksApi.Dtos.Listings;
using NooksApi.Extensions;
using NooksApi.Services.Listings;

namespace NooksApi.Endpoints.Listings;

public sealed class SearchListingsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder endpoint)
    {
        endpoint.MapGet("/listings/search",
                async ([AsParameters] SearchListingsQuery query, ListingService service, CancellationToken cancellationToken)
                    => Results.Ok(await service.SearchListingsAsync(query, cancellationToken)))
            .WithValidation<SearchListingsQuery>()
            .WithName("SearchListings")
            .WithTags("Listings")
            .Produces<PagedResultDto<ListingShortDto>>();
    }
}
