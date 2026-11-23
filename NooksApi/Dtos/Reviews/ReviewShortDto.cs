using System.Linq.Expressions;
using NooksApi.Data.Entities;

namespace NooksApi.Dtos.Reviews;

public sealed record ReviewShortDto
{
    public required Guid Id { get; init; }
    public string? UserDisplayName { get; init; }
    public required int Rating { get; init; }
    public string? Body { get; init; }
    public required DateTime CreatedAt { get; init; }

    public static Expression<Func<Review, ReviewShortDto>> QueryProjection => x =>
        new ReviewShortDto
        {
            Id = x.Id,
            UserDisplayName = x.User != null ? x.User.DisplayName : null,
            Rating = x.Rating,
            Body = x.Body,
            CreatedAt = x.CreatedAt
        };
}
