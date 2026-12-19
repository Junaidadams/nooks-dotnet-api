using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using NetTopologySuite;
using NetTopologySuite.Geometries;
using NooksApi.Constants;
using NooksApi.Data;
using NooksApi.Data.Entities;
using NooksApi.Data.Enums;
using NooksApi.Services;
using NooksApi.Tests.Infrastructure;
using Xunit;

namespace NooksApi.Tests.Listings;

[Collection(PostgresCollectionDefinition.Name)]
public class OpenNowTests
{
    private const string NearbyUrl = "/listings/nearby?latitude=-33.9249&longitude=18.4241&radiusKm=5";

    private static readonly GeometryFactory GeometryFactory =
        NtsGeometryServices.Instance.CreateGeometryFactory(LocationConstants.Wgs84Srid);

    private readonly PostgisContainerFixture _postgres;

    public OpenNowTests(PostgisContainerFixture postgres)
    {
        _postgres = postgres;
    }

    private static Listing CreateListing(string name, params (DayOfWeek Day, string OpensAt, string ClosesAt)[] periods)
    {
        var listing = new Listing
        {
            Slug = SlugService.Slugify(name),
            Name = name,
            Category = ListingCategory.Restaurant,
            Location = GeometryFactory.CreatePoint(new Coordinate(18.4241, -33.9249)),
            Status = ListingStatus.Approved,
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

    private async Task<NooksApiFactory> CreateFactoryAsync(DateTimeOffset utcNow)
    {
        var factory = new NooksApiFactory(await _postgres.CreateDatabaseAsync(), timeProvider: new FixedTimeProvider(utcNow));

        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<NooksDbContext>();

        dbContext.Listings.AddRange(
            CreateListing("Day Cafe", (DayOfWeek.Friday, "09:00", "17:00")),
            CreateListing("Night Spot", (DayOfWeek.Friday, "18:00", "02:00")),
            CreateListing("Jumuah Place", (DayOfWeek.Friday, "09:00", "12:30"), (DayOfWeek.Friday, "14:00", "17:00")),
            CreateListing("No Hours"));

        await dbContext.SaveChangesAsync();

        return factory;
    }

    private static async Task<Dictionary<string, bool?>> GetOpenFlagsAsync(HttpClient client, string url)
    {
        var json = await client.GetStringAsync(url);
        using var document = JsonDocument.Parse(json);

        return document.RootElement.GetProperty("items").EnumerateArray().ToDictionary(
            item => item.GetProperty("slug").GetString()!,
            item => item.GetProperty("isOpenNow").ValueKind == JsonValueKind.Null
                ? (bool?)null
                : item.GetProperty("isOpenNow").GetBoolean());
    }

    [Fact]
    public async Task NearbyFlagsOpenClosedAndUnknownListings()
    {
        await using var factory = await CreateFactoryAsync(new DateTimeOffset(2026, 12, 18, 8, 0, 0, TimeSpan.Zero));
        using var client = factory.CreateClient();

        var flags = await GetOpenFlagsAsync(client, $"{NearbyUrl}&includeNotCertified=true");

        Assert.Equal(true, flags["day-cafe"]);
        Assert.Equal(false, flags["night-spot"]);
        Assert.Equal(true, flags["jumuah-place"]);
        Assert.Null(flags["no-hours"]);
    }

    [Fact]
    public async Task OpenNowFilterExcludesClosedAndUnknownListings()
    {
        await using var factory = await CreateFactoryAsync(new DateTimeOffset(2026, 12, 18, 8, 0, 0, TimeSpan.Zero));
        using var client = factory.CreateClient();

        var flags = await GetOpenFlagsAsync(client, $"{NearbyUrl}&openNow=true");

        Assert.Equal(["day-cafe", "jumuah-place"], flags.Keys.Order());
    }

    [Fact]
    public async Task JumuahBreakClosesTheSplitListingOnly()
    {
        await using var factory = await CreateFactoryAsync(new DateTimeOffset(2026, 12, 18, 11, 0, 0, TimeSpan.Zero));
        using var client = factory.CreateClient();

        var flags = await GetOpenFlagsAsync(client, $"{NearbyUrl}&openNow=true");

        Assert.Equal(["day-cafe"], flags.Keys);
    }

    [Fact]
    public async Task OvernightListingIsOpenAfterMidnightOnTheNextDay()
    {
        await using var factory = await CreateFactoryAsync(new DateTimeOffset(2026, 12, 18, 23, 0, 0, TimeSpan.Zero));
        using var client = factory.CreateClient();

        var flags = await GetOpenFlagsAsync(client, $"{NearbyUrl}&openNow=true");

        Assert.Equal(["night-spot"], flags.Keys);
    }

    [Fact]
    public async Task DetailReportsOpenNow()
    {
        await using var factory = await CreateFactoryAsync(new DateTimeOffset(2026, 12, 18, 8, 0, 0, TimeSpan.Zero));
        using var client = factory.CreateClient();

        using var open = JsonDocument.Parse(await client.GetStringAsync("/listings/day-cafe"));
        using var unknown = JsonDocument.Parse(await client.GetStringAsync("/listings/no-hours"));

        Assert.True(open.RootElement.GetProperty("isOpenNow").GetBoolean());
        Assert.Equal(JsonValueKind.Null, unknown.RootElement.GetProperty("isOpenNow").ValueKind);
    }
}
