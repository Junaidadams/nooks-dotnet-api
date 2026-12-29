using Microsoft.Extensions.DependencyInjection;
using NooksApi.Data;
using NooksApi.Services.Listings;
using NooksApi.Tests.Infrastructure;
using Xunit;

namespace NooksApi.Tests.Services;

[Collection(PostgresCollectionDefinition.Name)]
public class SlugServiceTests
{
    private readonly PostgisContainerFixture _postgres;

    public SlugServiceTests(PostgisContainerFixture postgres)
    {
        _postgres = postgres;
    }

    [Theory]
    [InlineData("Bo-Kaap Bites", "Bo-Kaap", "bo-kaap-bites-bo-kaap")]
    [InlineData("Café Zoë", "Sea Point", "cafe-zoe-sea-point")]
    [InlineData("Pizza  Place!", "Gardens", "pizza-place-gardens")]
    public void BuildSlugCombinesNameAndSuburb(string name, string suburb, string expected)
    {
        Assert.Equal(expected, SlugService.BuildSlug(name, suburb));
    }

    [Fact]
    public async Task SameNameInDifferentSuburbsGetsDifferentSlugs()
    {
        await using var factory = new NooksApiFactory(await _postgres.CreateDatabaseAsync());
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<NooksDbContext>();
        var slugService = scope.ServiceProvider.GetRequiredService<SlugService>();

        var first = TestData.CreateListing("Pizza Place");
        dbContext.Listings.Add(first);
        await dbContext.SaveChangesAsync();

        var otherSuburb = await slugService.GenerateUniqueSlugAsync("Pizza Place", "Claremont");
        var sameSuburb = await slugService.GenerateUniqueSlugAsync("Pizza Place", TestData.Suburb);

        Assert.Equal("pizza-place-claremont", otherSuburb);
        Assert.Equal("pizza-place-gardens-2", sameSuburb);
    }
}
