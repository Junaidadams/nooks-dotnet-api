using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using NooksApi.Data;
using NooksApi.Data.Entities;
using NooksApi.Tests.Infrastructure;
using Xunit;

namespace NooksApi.Tests.Listings;

[Collection(PostgresCollectionDefinition.Name)]
public class ListingShortDtoTests
{
    private const string NearbyUrl = "/listings/nearby?latitude=-33.9249&longitude=18.4241&radiusKm=5";

    private readonly PostgisContainerFixture _postgres;

    public ListingShortDtoTests(PostgisContainerFixture postgres)
    {
        _postgres = postgres;
    }

    private async Task<NooksApiFactory> CreateFactoryAsync()
    {
        var factory = new NooksApiFactory(await _postgres.CreateDatabaseAsync());

        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<NooksDbContext>();

        var listing = TestData.CreateListing("Alpha Grill");
        listing.Photos.Add(new ListingPhoto { StorageKey = "alpha/second.jpg", SortOrder = 2 });
        listing.Photos.Add(new ListingPhoto { StorageKey = "alpha/first.jpg", SortOrder = 1 });

        var hiddenPhoto = new ListingPhoto { StorageKey = "alpha/hidden.jpg", SortOrder = 0 };
        hiddenPhoto.Deactivate();
        listing.Photos.Add(hiddenPhoto);

        dbContext.Listings.Add(listing);
        await dbContext.SaveChangesAsync();

        return factory;
    }

    [Fact]
    public async Task NearbyReturnsDistanceCoordinatesAndOrderedActivePhotos()
    {
        await using var factory = await CreateFactoryAsync();
        using var client = factory.CreateClient();

        using var nearby = JsonDocument.Parse(await client.GetStringAsync(NearbyUrl));
        var item = nearby.RootElement.GetProperty("items")[0];

        Assert.Equal(JsonValueKind.Number, item.GetProperty("distanceMeters").ValueKind);
        Assert.Equal(-33.9249, item.GetProperty("latitude").GetDouble(), 4);
        Assert.Equal(18.4241, item.GetProperty("longitude").GetDouble(), 4);
        Assert.Equal(
            ["https://img.test/alpha/first.jpg", "https://img.test/alpha/second.jpg"],
            item.GetProperty("photos").EnumerateArray().Select(x => x.GetProperty("url").GetString()));
    }

    [Fact]
    public async Task SearchReturnsCoordinatesAndPhotosWithoutDistance()
    {
        await using var factory = await CreateFactoryAsync();
        using var client = factory.CreateClient();

        using var search = JsonDocument.Parse(await client.GetStringAsync("/listings/search?q=alpha"));
        var item = search.RootElement.GetProperty("items")[0];

        Assert.Equal(JsonValueKind.Null, item.GetProperty("distanceMeters").ValueKind);
        Assert.Equal(-33.9249, item.GetProperty("latitude").GetDouble(), 4);
        Assert.Equal(2, item.GetProperty("photos").GetArrayLength());
        Assert.True(item.TryGetProperty("isOpenNow", out _));
    }
}
