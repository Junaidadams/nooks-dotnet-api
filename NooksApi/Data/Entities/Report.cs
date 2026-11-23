using NooksApi.Data.Enums;

namespace NooksApi.Data.Entities;

public class Report
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid? ListingId { get; set; }
    public Guid? ReviewId { get; set; }
    public Guid? ReporterId { get; set; }
    public ListingReportReason? ListingReason { get; set; }
    public ReviewReportReason? ReviewReason { get; set; }
    public string? Details { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ResolvedAt { get; set; }
    public Guid? ResolvedById { get; set; }
    public string? Resolution { get; set; }

    public Listing? Listing { get; set; }
    public Review? Review { get; set; }
    public AppUser? Reporter { get; set; }
    public AppUser? ResolvedBy { get; set; }
}
