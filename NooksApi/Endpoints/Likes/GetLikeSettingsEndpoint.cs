using System.Security.Claims;
using NooksApi.Dtos.Likes;
using NooksApi.Extensions;
using NooksApi.Services;

namespace NooksApi.Endpoints.Likes;

public sealed class GetLikeSettingsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder endpoint)
    {
        endpoint.MapGet("/me/likes/settings",
                async (ClaimsPrincipal user, ListingLikeService service, CancellationToken cancellationToken) =>
                {
                    var userId = user.GetUserId();

                    if (userId is null)
                    {
                        return Results.Unauthorized();
                    }

                    var settings = await service.GetSettingsAsync(userId.Value, cancellationToken);

                    return settings is null ? Results.NotFound() : Results.Ok(settings);
                })
            .RequireAuthorization()
            .WithName("GetLikeSettings")
            .WithTags("Likes")
            .Produces<LikeSettingsDto>()
            .Produces(StatusCodes.Status404NotFound);
    }
}
