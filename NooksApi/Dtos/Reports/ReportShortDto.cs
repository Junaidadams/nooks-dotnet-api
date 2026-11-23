using System.Linq.Expressions;
using NooksApi.Data.Entities;
using NooksApi.Data.Enums;

namespace NooksApi.Dtos.Reports;

public sealed record ReportShortDto
{
    public required Guid Id { get; init; }
    public Guid? ListingId { get; init; }
    public Guid? ReviewId { get; init; }
    public ListingReportReason? ListingReason { get; init; }
    public ReviewReportReason? ReviewReason { get; init; }
    public required DateTime CreatedAt { get; init; }
    public DateTime? ResolvedAt { get; init; }

    public static Expression<Func<Report, ReportShortDto>> QueryProjection => x =>
        new ReportShortDto
        {
            Id = x.Id,
            ListingId = x.ListingId,
            ReviewId = x.ReviewId,
            ListingReason = x.ListingReason,
            ReviewReason = x.ReviewReason,
            CreatedAt = x.CreatedAt,
            ResolvedAt = x.ResolvedAt
        };
}
