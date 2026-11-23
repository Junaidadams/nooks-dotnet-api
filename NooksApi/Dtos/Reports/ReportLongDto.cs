using System.Linq.Expressions;
using NooksApi.Data.Entities;
using NooksApi.Data.Enums;

namespace NooksApi.Dtos.Reports;

public sealed record ReportLongDto
{
    public required Guid Id { get; init; }
    public Guid? ListingId { get; init; }
    public Guid? ReviewId { get; init; }
    public Guid? ReporterId { get; init; }
    public ListingReportReason? ListingReason { get; init; }
    public ReviewReportReason? ReviewReason { get; init; }
    public string? Details { get; init; }
    public required DateTime CreatedAt { get; init; }
    public DateTime? ResolvedAt { get; init; }
    public Guid? ResolvedById { get; init; }
    public string? Resolution { get; init; }

    public static Expression<Func<Report, ReportLongDto>> QueryProjection => x =>
        new ReportLongDto
        {
            Id = x.Id,
            ListingId = x.ListingId,
            ReviewId = x.ReviewId,
            ReporterId = x.ReporterId,
            ListingReason = x.ListingReason,
            ReviewReason = x.ReviewReason,
            Details = x.Details,
            CreatedAt = x.CreatedAt,
            ResolvedAt = x.ResolvedAt,
            ResolvedById = x.ResolvedById,
            Resolution = x.Resolution
        };
}
