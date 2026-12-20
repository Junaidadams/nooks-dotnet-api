using System.Security.Claims;
using Microsoft.AspNetCore.RateLimiting;
using NooksApi.Constants;
using NooksApi.Dtos.Likes;
using NooksApi.Extensions;
using NooksApi.Services;

namespace NooksApi.Endpoints.Likes;

public sealed class UpdateLikeSettingsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder endpoint)
    {
        endpoint.MapPut("/me/likes/settings",
                async (UpdateLikeSettingsRequest request, ClaimsPrincipal user, ListingLikeService service, CancellationToken cancellationToken) =>
                {
                    var userId = user.GetUserId();

                    if (userId is null)
                    {
                        return Results.Unauthorized();
                    }

                    var updated = await service.UpdateSettingsAsync(userId.Value, request.IsAnonymous, cancellationToken);

                    return updated ? Results.NoContent() : Results.NotFound();
                })
            .RequireAuthorization()
            .RequireRateLimiting(RateLimitConstants.PublicWrite)
            .WithName("UpdateLikeSettings")
            .WithTags("Likes")
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status404NotFound);
    }
}
