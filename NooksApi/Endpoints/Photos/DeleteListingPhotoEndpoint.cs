using System.Security.Claims;
using Microsoft.AspNetCore.RateLimiting;
using NooksApi.Constants;
using NooksApi.Extensions;
using NooksApi.Services.Photos;

namespace NooksApi.Endpoints.Photos;

public sealed class DeleteListingPhotoEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder endpoint)
    {
        endpoint.MapDelete("/listings/{slug}/photos/{photoId:guid}",
                async (string slug, Guid photoId, ClaimsPrincipal user, ListingPhotoService service, CancellationToken cancellationToken) =>
                {
                    var userId = user.GetRequiredUserId();

                    var status = await service.DeleteAsync(userId, slug, photoId, cancellationToken);

                    return status switch
                    {
                        PhotoDeleteStatus.Deleted => Results.NoContent(),
                        PhotoDeleteStatus.Forbidden => Results.Forbid(),
                        _ => Results.NotFound()
                    };
                })
            .RequireAuthorization()
            .RequireRateLimiting(RateLimitConstants.PublicWrite)
            .WithName("DeleteListingPhoto")
            .WithTags("Photos")
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound);
    }
}
