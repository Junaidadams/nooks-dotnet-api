using NetTopologySuite;
using NetTopologySuite.Geometries;
using NooksApi.Constants;
using NooksApi.Data.Entities;
using NooksApi.Data.Enums;
using NooksApi.Services.Listings;

namespace NooksApi.Tests.Infrastructure;

public static class TestData
{
    public const string Suburb = "Gardens";

    private static readonly GeometryFactory GeometryFactory =
        NtsGeometryServices.Instance.CreateGeometryFactory(LocationConstants.Wgs84Srid);

    public static Listing CreateListing(
        string name,
        ListingStatus status = ListingStatus.Approved,
        params (DayOfWeek Day, string OpensAt, string ClosesAt)[] periods)
    {
        var listing = new Listing
        {
            Slug = SlugService.BuildSlug(name, Suburb),
            Name = name,
            Suburb = Suburb,
            Category = ListingCategory.Restaurant,
            Location = GeometryFactory.CreatePoint(new Coordinate(18.4241, -33.9249)),
            Status = status,
            HalaalStatus = HalaalStatus.Certified
        };

        foreach (var period in periods)
        {
            listing.OpeningPeriods.Add(new OpeningPeriod
            {
                Day = period.Day,
                OpensAt = TimeOnly.Parse(period.OpensAt),
                ClosesAt = TimeOnly.Parse(period.ClosesAt)
            });
        }

        return listing;
    }

    public static AppUser CreateUser(Guid id, string userName, string? displayName, bool likesAreAnonymous = false)
        => new()
        {
            Id = id,
            UserName = userName,
            Email = $"{userName}@example.test",
            DisplayName = displayName,
            LikesAreAnonymous = likesAreAnonymous
        };
}
