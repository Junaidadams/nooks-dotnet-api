using Microsoft.AspNetCore.RateLimiting;
using NooksApi.Constants;
using NooksApi.Dtos.Geocoding;
using NooksApi.Extensions;
using NooksApi.Services.Geocoding;

namespace NooksApi.Endpoints.Geocoding;

public sealed class GeocodeReverseEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder endpoint)
    {
        endpoint.MapGet("/geocode/reverse",
                async ([AsParameters] GeocodeReverseQuery query, GeocodingService service, CancellationToken cancellationToken) =>
                {
                    var result = await service.ReverseAsync(query.Latitude, query.Longitude, cancellationToken);

                    return result is null ? Results.NotFound() : Results.Ok(result);
                })
            .WithValidation<GeocodeReverseQuery>()
            .RequireRateLimiting(RateLimitConstants.Geocode)
            .WithName("GeocodeReverse")
            .WithTags("Geocoding")
            .Produces<GeocodeResultDto>()
            .Produces(StatusCodes.Status404NotFound);
    }
}
