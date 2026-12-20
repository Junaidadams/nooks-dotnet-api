using System.Security.Claims;
using NooksApi.Extensions;
using NooksApi.Services;

namespace NooksApi.Endpoints.Likes;

public sealed class GetMyLikedListingIdsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder endpoint)
    {
        endpoint.MapGet("/me/likes/ids",
                async (ClaimsPrincipal user, ListingLikeService service, CancellationToken cancellationToken) =>
                {
                    var userId = user.GetUserId();

                    if (userId is null)
                    {
                        return Results.Unauthorized();
                    }

                    return Results.Ok(await service.GetMyLikedListingIdsAsync(userId.Value, cancellationToken));
                })
            .RequireAuthorization()
            .WithName("GetMyLikedListingIds")
            .WithTags("Likes")
            .Produces<List<Guid>>();
    }
}
