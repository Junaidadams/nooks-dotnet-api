using System.Security.Claims;
using Microsoft.AspNetCore.RateLimiting;
using NooksApi.Constants;
using NooksApi.Extensions;
using NooksApi.Services;

namespace NooksApi.Endpoints.Likes;

public sealed class UnlikeListingEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder endpoint)
    {
        endpoint.MapDelete("/listings/{slug}/like",
                async (string slug, ClaimsPrincipal user, ListingLikeService service, CancellationToken cancellationToken) =>
                {
                    var userId = user.GetUserId();

                    if (userId is null)
                    {
                        return Results.Unauthorized();
                    }

                    var found = await service.UnlikeAsync(userId.Value, slug, cancellationToken);

                    return found ? Results.NoContent() : Results.NotFound();
                })
            .RequireAuthorization()
            .RequireRateLimiting(RateLimitConstants.PublicWrite)
            .WithName("UnlikeListing")
            .WithTags("Likes")
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status404NotFound);
    }
}
