using NooksApi.Dtos.Likes;
using NooksApi.Services.Likes;

namespace NooksApi.Endpoints.Likes;

public sealed class GetListingLikesEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder endpoint)
    {
        endpoint.MapGet("/listings/{slug}/likes",
                async (string slug, ListingLikeService service, CancellationToken cancellationToken) =>
                {
                    var likes = await service.GetLikesAsync(slug, cancellationToken);

                    return likes is null ? Results.NotFound() : Results.Ok(likes);
                })
            .WithName("GetListingLikes")
            .WithTags("Likes")
            .Produces<ListingLikesDto>()
            .Produces(StatusCodes.Status404NotFound);
    }
}
