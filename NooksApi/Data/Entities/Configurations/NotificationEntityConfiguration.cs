using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace NooksApi.Data.Entities.Configurations;

public class NotificationEntityConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.ToTable("notifications");

        builder.HasKey(x => x.Id);

        builder.HasIndex(x => x.UniqueId)
            .IsUnique();

        builder.Property(x => x.Id)
            .ValueGeneratedOnAdd();

        builder.Property(x => x.RecipientName)
            .IsRequired();

        builder.Property(x => x.RecipientEmail)
            .IsRequired();

        builder.Property(x => x.Subject)
            .IsRequired();

        builder.Property(x => x.Message)
            .HasColumnType("text")
            .IsRequired();

        builder.Property(x => x.Format)
            .IsRequired();

        builder.Property(x => x.Status)
            .IsRequired();

        builder.Property(x => x.FailureReason)
            .HasColumnType("text");

        builder.Property(x => x.SentAt)
            .HasColumnType("timestamp with time zone");

        builder.Property(x => x.NextAttemptAt)
            .HasColumnType("timestamp with time zone");

        builder.HasIndex(x => new { x.Status, x.NextAttemptAt });

        builder.Property(x => x.CreatedAt)
            .HasDefaultValueSql("now()");
    }
}