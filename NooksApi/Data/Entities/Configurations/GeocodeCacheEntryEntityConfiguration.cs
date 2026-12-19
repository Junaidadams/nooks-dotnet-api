using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace NooksApi.Data.Entities.Configurations;

public class GeocodeCacheEntryEntityConfiguration : IEntityTypeConfiguration<GeocodeCacheEntry>
{
    public void Configure(EntityTypeBuilder<GeocodeCacheEntry> builder)
    {
        builder.HasIndex(x => x.CacheKey)
            .IsUnique();

        builder.Property(x => x.CacheKey)
            .IsRequired();

        builder.Property(x => x.ResponseJson)
            .HasColumnType("text")
            .IsRequired();
    }
}
