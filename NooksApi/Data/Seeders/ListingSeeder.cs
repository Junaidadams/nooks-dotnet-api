using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NetTopologySuite;
using NetTopologySuite.Geometries;
using NooksApi.Constants;
using NooksApi.Data.Entities;
using NooksApi.Data.Enums;
using NooksApi.Services;

namespace NooksApi.Data.Seeders;

public static class ListingSeeder
{
    private const string SeedFileName = "listings.seed.json";
    private const string SelfCertified = "Self-Certified";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private static readonly GeometryFactory GeometryFactory =
        NtsGeometryServices.Instance.CreateGeometryFactory(LocationConstants.Wgs84Srid);

    public static async Task SeedAsync(NooksDbContext dbContext, CancellationToken cancellationToken = default)
    {
        var listingsExist = await dbContext.Listings.AnyAsync(cancellationToken);

        if (listingsExist)
        {
            return;
        }

        var path = Path.Combine(AppContext.BaseDirectory, "Data", "Seeders", SeedFileName);
        var json = await File.ReadAllTextAsync(path, cancellationToken);
        var seedListings = JsonSerializer.Deserialize<List<SeedListing>>(json, JsonOptions) ?? [];

        var certifiers = await dbContext.Certifiers.ToDictionaryAsync(x => x.ShortName, cancellationToken);
        var usedSlugs = new HashSet<string>();

        foreach (var seedListing in seedListings)
        {
            var suburb = GetSuburb(seedListing.Address);
            var certifier = seedListing.CertifiedBy is not null && certifiers.TryGetValue(seedListing.CertifiedBy, out var match)
                ? match
                : null;

            var listing = new Listing
            {
                Slug = GetUniqueSlug(seedListing.Name, suburb, usedSlugs),
                Name = seedListing.Name,
                Description = seedListing.Description,
                Category = MapCategory(seedListing.Category),
                AddressLine = seedListing.Address,
                Suburb = suburb,
                Location = GeometryFactory.CreatePoint(new Coordinate(seedListing.Lng, seedListing.Lat)),
                Phone = seedListing.Phone,
                Email = seedListing.Email,
                Website = seedListing.Website,
                Status = ListingStatus.Approved,
                HalaalStatus = certifier is null ? HalaalStatus.NotCertified : HalaalStatus.Certified,
                CertifierId = certifier?.Id,
                HalaalNote = seedListing.CertifiedBy == SelfCertified ? "Self-certified" : null
            };

            foreach (var day in new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday })
            {
                listing.OpeningPeriods.Add(new OpeningPeriod
                {
                    Day = day,
                    OpensAt = new TimeOnly(9, 0),
                    ClosesAt = new TimeOnly(17, 0)
                });
            }

            dbContext.Listings.Add(listing);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static string? GetSuburb(string address)
    {
        var parts = address.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

        if (parts.Length < 2 || parts[1] == "Cape Town")
        {
            return null;
        }

        return parts[1];
    }

    private static string GetUniqueSlug(string name, string? suburb, HashSet<string> usedSlugs)
    {
        var slug = SlugService.Slugify(name);

        if (usedSlugs.Contains(slug) && suburb is not null)
        {
            slug = $"{slug}-{SlugService.Slugify(suburb)}";
        }

        var uniqueSlug = slug;
        var suffix = 2;

        while (!usedSlugs.Add(uniqueSlug))
        {
            uniqueSlug = $"{slug}-{suffix++}";
        }

        return uniqueSlug;
    }

    private static ListingCategory MapCategory(string category) => category.ToLowerInvariant() switch
    {
        "restaurant" => ListingCategory.Restaurant,
        "takeaway" => ListingCategory.Takeaway,
        "cafe" or "café" => ListingCategory.Cafe,
        "bakery" => ListingCategory.Bakery,
        "deli" => ListingCategory.Deli,
        "fast food" => ListingCategory.FastFood,
        _ => throw new InvalidOperationException($"Unmapped seed category '{category}'.")
    };

    private sealed record SeedListing(
        string Name,
        string? Description,
        double Lat,
        double Lng,
        string Address,
        string Category,
        string? CertifiedBy,
        string? Phone,
        string? Email,
        string? Website);
}
