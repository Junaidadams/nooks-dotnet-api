using System.Linq.Expressions;
using NooksApi.Data.Entities;
using NooksApi.Data.Enums;

namespace NooksApi.Dtos.Reviews;

public sealed record ReviewLongDto
{
    public required Guid Id { get; init; }
    public required Guid ListingId { get; init; }
    public required string ListingName { get; init; }
    public Guid? UserId { get; init; }
    public string? UserDisplayName { get; init; }
    public required int Rating { get; init; }
    public string? Body { get; init; }
    public required ReviewStatus Status { get; init; }
    public required bool Active { get; init; }
    public required DateTime CreatedAt { get; init; }
    public DateTime? UpdatedAt { get; init; }

    public static Expression<Func<Review, ReviewLongDto>> QueryProjection => x =>
        new ReviewLongDto
        {
            Id = x.Id,
            ListingId = x.ListingId,
            ListingName = x.Listing!.Name,
            UserId = x.UserId,
            UserDisplayName = x.User != null ? x.User.DisplayName : null,
            Rating = x.Rating,
            Body = x.Body,
            Status = x.Status,
            Active = x.Active,
            CreatedAt = x.CreatedAt,
            UpdatedAt = x.UpdatedAt
        };
}
