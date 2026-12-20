namespace NooksApi.Endpoints.Likes;

public static class LikeEndpoints
{
    public static IEndpointRouteBuilder MapLikes(this IEndpointRouteBuilder endpoint)
    {
        new LikeListingEndpoint().MapEndpoint(endpoint);
        new UnlikeListingEndpoint().MapEndpoint(endpoint);
        new GetListingLikesEndpoint().MapEndpoint(endpoint);
        new GetMyLikesEndpoint().MapEndpoint(endpoint);
        new GetMyLikedListingIdsEndpoint().MapEndpoint(endpoint);
        new GetLikeSettingsEndpoint().MapEndpoint(endpoint);
        new UpdateLikeSettingsEndpoint().MapEndpoint(endpoint);

        return endpoint;
    }
}
