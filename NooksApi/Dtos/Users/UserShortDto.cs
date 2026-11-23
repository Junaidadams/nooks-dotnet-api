using System.Linq.Expressions;
using NooksApi.Data.Entities;

namespace NooksApi.Dtos.Users;

public sealed record UserShortDto
{
    public required Guid Id { get; init; }
    public string? DisplayName { get; init; }
    public string? AvatarKey { get; init; }

    public static Expression<Func<AppUser, UserShortDto>> QueryProjection => x =>
        new UserShortDto
        {
            Id = x.Id,
            DisplayName = x.DisplayName,
            AvatarKey = x.AvatarKey
        };
}
