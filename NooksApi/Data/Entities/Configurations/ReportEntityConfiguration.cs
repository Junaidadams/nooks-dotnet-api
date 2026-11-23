using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace NooksApi.Data.Entities.Configurations;

public class ReportEntityConfiguration : IEntityTypeConfiguration<Report>
{
    public void Configure(EntityTypeBuilder<Report> builder)
    {
        builder.ToTable(t =>
        {
            t.HasCheckConstraint(
                "ck_reports_exactly_one_target",
                "(listing_id IS NULL) <> (review_id IS NULL)");

            t.HasCheckConstraint(
                "ck_reports_reason_matches_target",
                "(listing_id IS NOT NULL AND listing_reason IS NOT NULL AND review_reason IS NULL) OR " +
                "(review_id IS NOT NULL AND review_reason IS NOT NULL AND listing_reason IS NULL)");
        });

        builder.HasIndex(x => new { x.ReviewId, x.ReporterId })
            .IsUnique();

        builder.HasIndex(x => x.ResolvedAt);

        builder.HasOne(x => x.Listing)
            .WithMany()
            .HasForeignKey(x => x.ListingId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Review)
            .WithMany()
            .HasForeignKey(x => x.ReviewId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Reporter)
            .WithMany()
            .HasForeignKey(x => x.ReporterId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(x => x.ResolvedBy)
            .WithMany()
            .HasForeignKey(x => x.ResolvedById)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
