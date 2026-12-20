using System.Security.Claims;
using NooksApi.Dtos.Common;
using NooksApi.Dtos.Likes;
using NooksApi.Dtos.Listings;
using NooksApi.Extensions;
using NooksApi.Services;

namespace NooksApi.Endpoints.Likes;

public sealed class GetMyLikesEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder endpoint)
    {
        endpoint.MapGet("/me/likes",
                async ([AsParameters] MyLikesQuery query, ClaimsPrincipal user, ListingLikeService service, CancellationToken cancellationToken) =>
                {
                    var userId = user.GetUserId();

                    if (userId is null)
                    {
                        return Results.Unauthorized();
                    }

                    return Results.Ok(await service.GetMyLikesAsync(userId.Value, query, cancellationToken));
                })
            .RequireAuthorization()
            .WithValidation<MyLikesQuery>()
            .WithName("GetMyLikes")
            .WithTags("Likes")
            .Produces<PagedResultDto<ListingShortDto>>();
    }
}
