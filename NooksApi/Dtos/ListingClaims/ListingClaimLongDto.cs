using System.Linq.Expressions;
using NooksApi.Data.Entities;
using NooksApi.Data.Enums;

namespace NooksApi.Dtos.ListingClaims;

public sealed record ListingClaimLongDto
{
    public required Guid Id { get; init; }
    public required Guid ListingId { get; init; }
    public required string ListingName { get; init; }
    public required Guid UserId { get; init; }
    public required string Message { get; init; }
    public string? ContactPhone { get; init; }
    public required List<string> ProofKeys { get; init; }
    public required ListingClaimStatus Status { get; init; }
    public Guid? ReviewedById { get; init; }
    public DateTime? ReviewedAt { get; init; }
    public string? ReviewNote { get; init; }

    public static Expression<Func<ListingClaim, ListingClaimLongDto>> QueryProjection => x =>
        new ListingClaimLongDto
        {
            Id = x.Id,
            ListingId = x.ListingId,
            ListingName = x.Listing!.Name,
            UserId = x.UserId,
            Message = x.Message,
            ContactPhone = x.ContactPhone,
            ProofKeys = x.ProofKeys,
            Status = x.Status,
            ReviewedById = x.ReviewedById,
            ReviewedAt = x.ReviewedAt,
            ReviewNote = x.ReviewNote
        };
}
