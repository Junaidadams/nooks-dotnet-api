using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NooksApi.Constants;

namespace NooksApi.Data.Entities.Configurations;

public class ListingEntityConfiguration : IEntityTypeConfiguration<Listing>
{
    public void Configure(EntityTypeBuilder<Listing> builder)
    {
        builder.HasIndex(x => x.Slug).IsUnique();

        builder.Property(x => x.Suburb).IsRequired();

        builder.HasIndex(x => x.Status);

        builder.HasIndex(x => x.HalaalStatus);

        builder.Property(x => x.Location)
            .HasColumnType($"geography(Point,{LocationConstants.Wgs84Srid})")
            .IsRequired();

        builder.Property<uint>("xmin")
            .HasColumnType("xid")
            .ValueGeneratedOnAddOrUpdate()
            .IsConcurrencyToken();

        builder.HasIndex(x => x.Location).HasMethod("gist");

        builder.HasOne(x => x.Certifier)
            .WithMany()
            .HasForeignKey(x => x.CertifierId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(x => x.LastVerifiedBy)
            .WithMany()
            .HasForeignKey(x => x.LastVerifiedById)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(x => x.SubmittedBy)
            .WithMany()
            .HasForeignKey(x => x.SubmittedById)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
