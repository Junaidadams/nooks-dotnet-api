using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using NooksApi.Data;
using NooksApi.Data.Enums;
using NooksApi.Tests.Infrastructure;
using Xunit;

namespace NooksApi.Tests.Likes;

[Collection(PostgresCollectionDefinition.Name)]
public class LikeTests
{
    private const string NearbyUrl = "/listings/nearby?latitude=-33.9249&longitude=18.4241&radiusKm=5";

    private readonly PostgisContainerFixture _postgres;

    public LikeTests(PostgisContainerFixture postgres)
    {
        _postgres = postgres;
    }

    private static readonly Guid AishaId = Guid.CreateVersion7();
    private static readonly Guid YusufId = Guid.CreateVersion7();
    private static readonly Guid NoNameId = Guid.CreateVersion7();

    private async Task<NooksApiFactory> CreateFactoryAsync()
    {
        var factory = new NooksApiFactory(await _postgres.CreateDatabaseAsync());

        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<NooksDbContext>();

        var aisha = TestData.CreateUser(AishaId, "aisha", "Aisha");
        var yusuf = TestData.CreateUser(YusufId, "yusuf", "Yusuf", likesAreAnonymous: true);
        var noName = TestData.CreateUser(NoNameId, "noname", null);

        dbContext.Users.AddRange(aisha, yusuf, noName);
        dbContext.Listings.AddRange(
            TestData.CreateListing("Alpha Grill"),
            TestData.CreateListing("Beta Cafe"),
            TestData.CreateListing("Pending Place", ListingStatus.Pending));

        await dbContext.SaveChangesAsync();

        return factory;
    }

    private static HttpClient ClientFor(NooksApiFactory factory, Guid? userId = null)
    {
        var client = factory.CreateClient();

        if (userId is not null)
        {
            client.DefaultRequestHeaders.Add(TestAuthHandler.UserIdHeader, userId.Value.ToString());
        }

        return client;
    }

    private static async Task<JsonDocument> GetJsonAsync(HttpClient client, string url)
        => JsonDocument.Parse(await client.GetStringAsync(url));

    [Fact]
    public async Task LikingRequiresASignedInUser()
    {
        await using var factory = await CreateFactoryAsync();
        using var client = ClientFor(factory);

        var response = await client.PostAsync("/listings/alpha-grill-gardens/like", null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task LikingIsIdempotentAndCounted()
    {
        await using var factory = await CreateFactoryAsync();
        using var client = ClientFor(factory, AishaId);

        var first = await client.PostAsync("/listings/alpha-grill-gardens/like", null);
        var second = await client.PostAsync("/listings/alpha-grill-gardens/like", null);
        using var likes = await GetJsonAsync(client, "/listings/alpha-grill-gardens/likes");

        Assert.Equal(HttpStatusCode.NoContent, first.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, second.StatusCode);
        Assert.Equal(1, likes.RootElement.GetProperty("likeCount").GetInt32());
    }

    [Fact]
    public async Task UnlikingRemovesTheLikeAndIsIdempotent()
    {
        await using var factory = await CreateFactoryAsync();
        using var client = ClientFor(factory, AishaId);
        await client.PostAsync("/listings/alpha-grill-gardens/like", null);

        var first = await client.DeleteAsync("/listings/alpha-grill-gardens/like");
        var second = await client.DeleteAsync("/listings/alpha-grill-gardens/like");
        using var likes = await GetJsonAsync(client, "/listings/alpha-grill-gardens/likes");

        Assert.Equal(HttpStatusCode.NoContent, first.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, second.StatusCode);
        Assert.Equal(0, likes.RootElement.GetProperty("likeCount").GetInt32());
    }

    [Theory]
    [InlineData("no-such-listing")]
    [InlineData("pending-place-gardens")]
    public async Task LikingAnUnknownOrUnapprovedListingReturnsNotFound(string slug)
    {
        await using var factory = await CreateFactoryAsync();
        using var client = ClientFor(factory, AishaId);

        var response = await client.PostAsync($"/listings/{slug}/like", null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task OnlyNonAnonymousNamedUsersAreListedButEveryoneIsCounted()
    {
        await using var factory = await CreateFactoryAsync();

        foreach (var userId in new[] { AishaId, YusufId, NoNameId })
        {
            using var client = ClientFor(factory, userId);
            await client.PostAsync("/listings/alpha-grill-gardens/like", null);
        }

        using var anonymousClient = ClientFor(factory);
        using var likes = await GetJsonAsync(anonymousClient, "/listings/alpha-grill-gardens/likes");

        Assert.Equal(3, likes.RootElement.GetProperty("likeCount").GetInt32());
        Assert.Equal(["Aisha"], likes.RootElement.GetProperty("likers").EnumerateArray().Select(x => x.GetString()));
    }

    [Fact]
    public async Task TurningOnAnonymousLikesHidesTheNameButKeepsTheCount()
    {
        await using var factory = await CreateFactoryAsync();
        using var client = ClientFor(factory, AishaId);
        await client.PostAsync("/listings/alpha-grill-gardens/like", null);

        var update = await client.PutAsJsonAsync("/me/likes/settings", new { isAnonymous = true });
        using var settings = await GetJsonAsync(client, "/me/likes/settings");
        using var likes = await GetJsonAsync(client, "/listings/alpha-grill-gardens/likes");

        Assert.Equal(HttpStatusCode.NoContent, update.StatusCode);
        Assert.True(settings.RootElement.GetProperty("isAnonymous").GetBoolean());
        Assert.Equal(1, likes.RootElement.GetProperty("likeCount").GetInt32());
        Assert.Empty(likes.RootElement.GetProperty("likers").EnumerateArray());
    }

    [Fact]
    public async Task SettingsRejectMissingAuthenticationAndMissingBodyFields()
    {
        await using var factory = await CreateFactoryAsync();
        using var anonymousClient = ClientFor(factory);
        using var client = ClientFor(factory, AishaId);

        var unauthenticated = await anonymousClient.GetAsync("/me/likes/settings");
        var badBody = await client.PutAsJsonAsync("/me/likes/settings", new { });

        Assert.Equal(HttpStatusCode.Unauthorized, unauthenticated.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, badBody.StatusCode);
    }

    [Fact]
    public async Task MyLikesAndIdsOnlyIncludeTheCurrentUsersLikes()
    {
        await using var factory = await CreateFactoryAsync();
        using var aisha = ClientFor(factory, AishaId);
        using var yusuf = ClientFor(factory, YusufId);
        await aisha.PostAsync("/listings/alpha-grill-gardens/like", null);
        await aisha.PostAsync("/listings/beta-cafe-gardens/like", null);
        await yusuf.PostAsync("/listings/alpha-grill-gardens/like", null);

        using var myLikes = await GetJsonAsync(aisha, "/me/likes");
        using var myIds = await GetJsonAsync(aisha, "/me/likes/ids");
        using var yusufIds = await GetJsonAsync(yusuf, "/me/likes/ids");

        Assert.Equal(2, myLikes.RootElement.GetProperty("totalCount").GetInt32());
        Assert.Equal(["beta-cafe-gardens", "alpha-grill-gardens"], myLikes.RootElement.GetProperty("items").EnumerateArray().Select(x => x.GetProperty("slug").GetString()));
        Assert.Equal(2, myIds.RootElement.GetArrayLength());
        Assert.Equal(1, yusufIds.RootElement.GetArrayLength());
    }

    [Fact]
    public async Task LikeCountAppearsOnDetailNearbyAndSearch()
    {
        await using var factory = await CreateFactoryAsync();
        using var client = ClientFor(factory, AishaId);
        await client.PostAsync("/listings/alpha-grill-gardens/like", null);
        await ClientFor(factory, YusufId).PostAsync("/listings/alpha-grill-gardens/like", null);

        using var detail = await GetJsonAsync(client, "/listings/alpha-grill-gardens");
        using var nearby = await GetJsonAsync(client, NearbyUrl);
        using var search = await GetJsonAsync(client, "/listings/search?q=alpha");

        Assert.Equal(2, detail.RootElement.GetProperty("likeCount").GetInt32());
        Assert.Equal(2, nearby.RootElement.GetProperty("items").EnumerateArray().Single(x => x.GetProperty("slug").GetString() == "alpha-grill-gardens").GetProperty("likeCount").GetInt32());
        Assert.Equal(0, nearby.RootElement.GetProperty("items").EnumerateArray().Single(x => x.GetProperty("slug").GetString() == "beta-cafe-gardens").GetProperty("likeCount").GetInt32());
        Assert.Equal(2, search.RootElement.GetProperty("items")[0].GetProperty("likeCount").GetInt32());
    }
}
