using System.Security.Claims;
using Microsoft.AspNetCore.RateLimiting;
using NooksApi.Constants;
using NooksApi.Dtos.ListingPhotos;
using NooksApi.Extensions;
using NooksApi.Services.Photos;

namespace NooksApi.Endpoints.Photos;

public sealed class UploadListingPhotoEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder endpoint)
    {
        endpoint.MapPost("/listings/{slug}/photos",
                async (
                    string slug,
                    HttpRequest request,
                    ClaimsPrincipal user,
                    ListingPhotoService service,
                    CancellationToken cancellationToken) =>
                {
                    var userId = user.GetRequiredUserId();

                    var result = await service.UploadAsync(userId, slug, request.Body, request.ContentLength, cancellationToken);

                    return result.ToHttpResult(slug);
                })
            .RequireAuthorization()
            .RequireRateLimiting(RateLimitConstants.PhotoUpload)
            .WithName("UploadListingPhoto")
            .WithTags("Photos")
            .Accepts<byte[]>("image/jpeg", "image/png", "image/webp")
            .Produces<ListingPhotoShortDto>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status413PayloadTooLarge)
            .ProducesProblem(StatusCodes.Status415UnsupportedMediaType)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable)
            .Produces(StatusCodes.Status404NotFound);
    }
}
