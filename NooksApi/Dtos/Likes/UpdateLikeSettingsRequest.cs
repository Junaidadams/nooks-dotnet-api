namespace NooksApi.Dtos.Likes;

public sealed record UpdateLikeSettingsRequest
{
    public required bool IsAnonymous { get; init; }
}
