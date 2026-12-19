namespace NooksApi.Endpoints.Listings;

public static class ListingEndpoints
{
    public static IEndpointRouteBuilder MapListings(this IEndpointRouteBuilder endpoint)
    {
        new GetAllListingsEndpoint().MapEndpoint(endpoint);
        new GetNearbyListingsEndpoint().MapEndpoint(endpoint);
        new SearchListingsEndpoint().MapEndpoint(endpoint);
        new GetListingBySlugEndpoint().MapEndpoint(endpoint);

        return endpoint;
    }
}