using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace NooksApi.Data.Entities.Configurations;

public class ListingClaimEntityConfiguration : IEntityTypeConfiguration<ListingClaim>
{
    public void Configure(EntityTypeBuilder<ListingClaim> builder)
    {
        builder.HasIndex(x => x.ListingId);
        builder.HasIndex(x => x.Status);
        builder.Property(x => x.ProofKeys)
            .HasColumnType("text[]");
    }
}