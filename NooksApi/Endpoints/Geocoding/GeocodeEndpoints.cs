namespace NooksApi.Endpoints.Geocoding;

public static class GeocodeEndpoints
{
    public static IEndpointRouteBuilder MapGeocoding(this IEndpointRouteBuilder endpoint)
    {
        new GeocodeSearchEndpoint().MapEndpoint(endpoint);
        new GeocodeReverseEndpoint().MapEndpoint(endpoint);

        return endpoint;
    }
}
