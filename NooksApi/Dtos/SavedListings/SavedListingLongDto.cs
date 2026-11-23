using System.Linq.Expressions;
using NooksApi.Data.Entities;

namespace NooksApi.Dtos.SavedListings;

public sealed record SavedListingLongDto
{
    public required Guid UserId { get; init; }
    public required Guid ListingId { get; init; }
    public required string ListingSlug { get; init; }
    public required string ListingName { get; init; }
    public required DateTime SavedAt { get; init; }

    public static Expression<Func<SavedListing, SavedListingLongDto>> QueryProjection => x =>
        new SavedListingLongDto
        {
            UserId = x.UserId,
            ListingId = x.ListingId,
            ListingSlug = x.Listing!.Slug,
            ListingName = x.Listing!.Name,
            SavedAt = x.SavedAt
        };
}
