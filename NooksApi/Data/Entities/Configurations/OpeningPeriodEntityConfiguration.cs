using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace NooksApi.Data.Entities.Configurations;

public class OpeningPeriodEntityConfiguration : IEntityTypeConfiguration<OpeningPeriod>
{
    public void Configure(EntityTypeBuilder<OpeningPeriod> builder)
    {
        builder.HasIndex(x => x.ListingId);
      
        builder.HasOne(x => x.Listing)
            .WithMany(x => x.OpeningPeriods)
            .HasForeignKey(x => x.ListingId)
            .OnDelete(DeleteBehavior.Cascade);    }
}