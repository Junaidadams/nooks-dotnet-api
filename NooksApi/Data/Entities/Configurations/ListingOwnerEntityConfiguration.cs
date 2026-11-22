using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace NooksApi.Data.Entities.Configurations;

public class ListingOwnerEntityConfiguration : IEntityTypeConfiguration<ListingOwner>
{
    public void Configure(EntityTypeBuilder<ListingOwner> builder)
    {
        builder.HasKey(x => new { x.ListingId, x.UserId });
       
        builder.HasOne(x => x.Listing)
            .WithMany()
            .HasForeignKey(o => o.ListingId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}