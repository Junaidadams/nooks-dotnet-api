using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace NooksApi.Data.Entities.Configurations;

public class UserCertifierPreferenceEntityConfiguration : IEntityTypeConfiguration<UserCertifierPreference>
{
    public void Configure(EntityTypeBuilder<UserCertifierPreference> builder)
    {
        builder.HasKey(x => new { x.UserId, x.CertifierId });
        
        builder.HasOne(x => x.Certifier)
            .WithMany()
            .HasForeignKey(x => x.CertifierId);    }
}