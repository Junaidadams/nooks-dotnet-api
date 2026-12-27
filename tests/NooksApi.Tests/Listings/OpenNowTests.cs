using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using NooksApi.Data;
using NooksApi.Data.Enums;
using NooksApi.Tests.Infrastructure;
using Xunit;

namespace NooksApi.Tests.Listings;

[Collection(PostgresCollectionDefinition.Name)]
public class OpenNowTests
{
    private const string NearbyUrl = "/listings/nearby?latitude=-33.9249&longitude=18.4241&radiusKm=5";

    private readonly PostgisContainerFixture _postgres;

    public OpenNowTests(PostgisContainerFixture postgres)
    {
        _postgres = postgres;
    }

    private async Task<NooksApiFactory> CreateFactoryAsync(DateTimeOffset utcNow)
    {
        var factory = new NooksApiFactory(await _postgres.CreateDatabaseAsync(), timeProvider: new FixedTimeProvider(utcNow));

        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<NooksDbContext>();

        dbContext.Listings.AddRange(
            TestData.CreateListing("Day Cafe", ListingStatus.Approved, (DayOfWeek.Friday, "09:00", "17:00")),
            TestData.CreateListing("Night Spot", ListingStatus.Approved, (DayOfWeek.Friday, "18:00", "02:00")),
            TestData.CreateListing("Jumuah Place", ListingStatus.Approved, (DayOfWeek.Friday, "09:00", "12:30"), (DayOfWeek.Friday, "14:00", "17:00")),
            TestData.CreateListing("No Hours"));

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

        Assert.Equal(true, flags["day-cafe-gardens"]);
        Assert.Equal(false, flags["night-spot-gardens"]);
        Assert.Equal(true, flags["jumuah-place-gardens"]);
        Assert.Null(flags["no-hours-gardens"]);
    }

    [Fact]
    public async Task OpenNowFilterExcludesClosedAndUnknownListings()
    {
        await using var factory = await CreateFactoryAsync(new DateTimeOffset(2026, 12, 18, 8, 0, 0, TimeSpan.Zero));
        using var client = factory.CreateClient();

        var flags = await GetOpenFlagsAsync(client, $"{NearbyUrl}&openNow=true");

        Assert.Equal(["day-cafe-gardens", "jumuah-place-gardens"], flags.Keys.Order());
    }

    [Fact]
    public async Task JumuahBreakClosesTheSplitListingOnly()
    {
        await using var factory = await CreateFactoryAsync(new DateTimeOffset(2026, 12, 18, 11, 0, 0, TimeSpan.Zero));
        using var client = factory.CreateClient();

        var flags = await GetOpenFlagsAsync(client, $"{NearbyUrl}&openNow=true");

        Assert.Equal(["day-cafe-gardens"], flags.Keys);
    }

    [Fact]
    public async Task OvernightListingIsOpenAfterMidnightOnTheNextDay()
    {
        await using var factory = await CreateFactoryAsync(new DateTimeOffset(2026, 12, 18, 23, 0, 0, TimeSpan.Zero));
        using var client = factory.CreateClient();

        var flags = await GetOpenFlagsAsync(client, $"{NearbyUrl}&openNow=true");

        Assert.Equal(["night-spot-gardens"], flags.Keys);
    }

    [Fact]
    public async Task DetailReportsOpenNow()
    {
        await using var factory = await CreateFactoryAsync(new DateTimeOffset(2026, 12, 18, 8, 0, 0, TimeSpan.Zero));
        using var client = factory.CreateClient();

        using var open = JsonDocument.Parse(await client.GetStringAsync("/listings/day-cafe-gardens"));
        using var unknown = JsonDocument.Parse(await client.GetStringAsync("/listings/no-hours-gardens"));

        Assert.True(open.RootElement.GetProperty("isOpenNow").GetBoolean());
        Assert.Equal(JsonValueKind.Null, unknown.RootElement.GetProperty("isOpenNow").ValueKind);
    }
}
