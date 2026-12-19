using Microsoft.AspNetCore.RateLimiting;
using NooksApi.Constants;
using NooksApi.Dtos.Geocoding;
using NooksApi.Extensions;
using NooksApi.Services.Geocoding;

namespace NooksApi.Endpoints.Geocoding;

public sealed class GeocodeSearchEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder endpoint)
    {
        endpoint.MapGet("/geocode/search",
                async ([AsParameters] GeocodeSearchQuery query, GeocodingService service, CancellationToken cancellationToken)
                    => Results.Ok(await service.SearchAsync(query.Q, cancellationToken)))
            .WithValidation<GeocodeSearchQuery>()
            .RequireRateLimiting(RateLimitConstants.Geocode)
            .WithName("GeocodeSearch")
            .WithTags("Geocoding")
            .Produces<List<GeocodeResultDto>>();
    }
}
