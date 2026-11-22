using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using NooksApi.Data.Entities;

namespace NooksApi.Data;

public class NooksDbContext : IdentityDbContext<AppUser, IdentityRole<Guid>, Guid>
{
    public NooksDbContext(DbContextOptions<NooksDbContext> options)
        : base(options)
    {
    }

    public DbSet<Listing> Listings => Set<Listing>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Certifier> Certifiers => Set<Certifier>();
    public DbSet<OpeningPeriod> OpeningPeriods => Set<OpeningPeriod>();
    public DbSet<ListingPhoto> ListingPhotos => Set<ListingPhoto>();
    public DbSet<SavedListing> SavedListings => Set<SavedListing>();
    public DbSet<UserCertifierPreference> UserCertifierPreferences => Set<UserCertifierPreference>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<ReviewReport> ReviewReports => Set<ReviewReport>();
    public DbSet<ListingIssueReport> ListingIssueReports => Set<ListingIssueReport>();
    public DbSet<ListingClaim> ListingClaims => Set<ListingClaim>();
    public DbSet<ListingOwner> ListingOwners => Set<ListingOwner>();
    public DbSet<OutboxEmail> OutboxEmails => Set<OutboxEmail>();
    public DbSet<AuditEntry> AuditEntries => Set<AuditEntry>();
    public DbSet<GeocodeCacheEntry> GeocodeCacheEntries => Set<GeocodeCacheEntry>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.ApplyConfigurationsFromAssembly(typeof(NooksDbContext).Assembly);
    }
}
