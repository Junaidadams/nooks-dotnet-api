using System.Security.Claims;
using NooksApi.Dtos.Common;
using NooksApi.Dtos.Likes;
using NooksApi.Dtos.Listings;
using NooksApi.Extensions;
using NooksApi.Services.Likes;

namespace NooksApi.Endpoints.Likes;

public sealed class GetMyLikesEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder endpoint)
    {
        endpoint.MapGet("/me/likes",
                async ([AsParameters] MyLikesQuery query, ClaimsPrincipal user, ListingLikeService service, CancellationToken cancellationToken) =>
                {
                    var userId = user.GetRequiredUserId();

                    return Results.Ok(await service.GetMyLikesAsync(userId, query, cancellationToken));
                })
            .RequireAuthorization()
            .WithValidation<MyLikesQuery>()
            .WithName("GetMyLikes")
            .WithTags("Likes")
            .Produces<PagedResultDto<ListingShortDto>>();
    }
}
