using System.Linq.Expressions;
using NooksApi.Data.Entities;
using NooksApi.Data.Enums;

namespace NooksApi.Dtos.Users;

public sealed record UserLongDto
{
    public required Guid Id { get; init; }
    public string? DisplayName { get; init; }
    public string? AvatarKey { get; init; }
    public string? Email { get; init; }
    public required UserTier Tier { get; init; }
    public required bool ShowNotCertified { get; init; }
    public required List<int> PreferredCertifierIds { get; init; }
    public required DateTime CreatedAt { get; init; }

    public static Expression<Func<AppUser, UserLongDto>> QueryProjection => x =>
        new UserLongDto
        {
            Id = x.Id,
            DisplayName = x.DisplayName,
            AvatarKey = x.AvatarKey,
            Email = x.Email,
            Tier = x.Tier,
            ShowNotCertified = x.ShowNotCertified,
            PreferredCertifierIds = x.PreferredCertifierIds,
            CreatedAt = x.CreatedAt
        };
}
