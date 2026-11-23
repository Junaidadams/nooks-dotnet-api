namespace NooksApi.Endpoints.Listings;

public static class ListingEndpoints
{
    public static IEndpointRouteBuilder MapListings(this IEndpointRouteBuilder endpoint)
    {
        new GetAllListingsEndpoint().MapEndpoint(endpoint);

        return endpoint;
    }
}