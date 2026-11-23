using System.Linq.Expressions;
using NooksApi.Data.Entities;
using NooksApi.Data.Enums;

namespace NooksApi.Dtos.ListingClaims;

public sealed record ListingClaimShortDto
{
    public required Guid Id { get; init; }
    public required Guid ListingId { get; init; }
    public required string ListingName { get; init; }
    public required ListingClaimStatus Status { get; init; }

    public static Expression<Func<ListingClaim, ListingClaimShortDto>> QueryProjection => x =>
        new ListingClaimShortDto
        {
            Id = x.Id,
            ListingId = x.ListingId,
            ListingName = x.Listing!.Name,
            Status = x.Status
        };
}
