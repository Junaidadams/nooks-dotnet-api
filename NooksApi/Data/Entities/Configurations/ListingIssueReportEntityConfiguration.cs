using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace NooksApi.Data.Entities.Configurations;

public class ListingIssueReportEntityConfiguration : IEntityTypeConfiguration<ListingIssueReport>
{
    public void Configure(EntityTypeBuilder<ListingIssueReport> builder)
    {
        builder.HasIndex(x => x.ListingId);
    }
}