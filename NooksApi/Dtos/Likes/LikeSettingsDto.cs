namespace NooksApi.Dtos.Likes;

public sealed record LikeSettingsDto
{
    public required bool IsAnonymous { get; init; }
}
