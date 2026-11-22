using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace NooksApi.Data.Entities.Configurations;

public class ListingEntityConfiguration : IEntityTypeConfiguration<Listing>
{
    public void Configure(EntityTypeBuilder<Listing> builder)
    {
        builder.HasIndex(x => x.Slug).IsUnique();
        
        builder.HasIndex(x => x.Status);
        
        builder.HasIndex(x => x.HalaalStatus);
        
        builder.Property(x => x.Location).HasColumnType("geography(Point,4326)");
        
        builder.HasOne(x => x.Certifier)
            .WithMany()
            .HasForeignKey(x => x.CertifierId);
        
        builder.HasOne(x => x.LastVerifiedBy)
            .WithMany()
            .HasForeignKey(x => x.LastVerifiedById);
        
        builder.HasOne(x => x.SubmittedBy)
            .WithMany()
            .HasForeignKey(x => x.SubmittedById);
        }
}