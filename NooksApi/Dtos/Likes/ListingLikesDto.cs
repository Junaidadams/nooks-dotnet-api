namespace NooksApi.Dtos.Likes;

public sealed record ListingLikesDto
{
    public required int LikeCount { get; init; }
    public required List<string> Likers { get; init; }
}
