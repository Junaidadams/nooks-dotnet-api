using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace NooksApi.Data.Entities.Configurations;

public class ListingLikeEntityConfiguration : IEntityTypeConfiguration<ListingLike>
{
    public void Configure(EntityTypeBuilder<ListingLike> builder)
    {
        builder.HasKey(x => new { x.UserId, x.ListingId });

        builder.HasIndex(x => new { x.ListingId, x.LikedAt });

        builder.HasOne(x => x.Listing)
            .WithMany(x => x.Likes)
            .HasForeignKey(x => x.ListingId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.User)
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
