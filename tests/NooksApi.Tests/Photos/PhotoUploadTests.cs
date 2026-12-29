using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NooksApi.Data;
using NooksApi.Services.Storage;
using NooksApi.Tests.Infrastructure;
using Xunit;

namespace NooksApi.Tests.Photos;

[Collection(PostgresCollectionDefinition.Name)]
public class PhotoUploadTests
{
    private const string UploadUrl = "/listings/alpha-grill-gardens/photos";

    private static readonly Guid AishaId = Guid.CreateVersion7();
    private static readonly Guid YusufId = Guid.CreateVersion7();

    private readonly PostgisContainerFixture _postgres;

    public PhotoUploadTests(PostgisContainerFixture postgres)
    {
        _postgres = postgres;
    }

    private async Task<NooksApiFactory> CreateFactoryAsync(IReadOnlyDictionary<string, string>? settings = null)
    {
        var factory = new NooksApiFactory(await _postgres.CreateDatabaseAsync(), settings: settings);

        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<NooksDbContext>();

        dbContext.Users.AddRange(
            TestData.CreateUser(AishaId, "aisha", "Aisha"),
            TestData.CreateUser(YusufId, "yusuf", "Yusuf"));
        dbContext.Listings.Add(TestData.CreateListing("Alpha Grill"));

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

    private static ByteArrayContent ImageContent(byte[] bytes, string contentType = "image/jpeg")
    {
        var content = new ByteArrayContent(bytes);
        content.Headers.ContentType = new MediaTypeHeaderValue(contentType);

        return content;
    }

    [Fact]
    public async Task UploadRequiresASignedInUser()
    {
        await using var factory = await CreateFactoryAsync();
        using var client = ClientFor(factory);

        var response = await client.PostAsync(UploadUrl, ImageContent(TestImages.Create(400, 300)));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task UploadToAnUnknownListingReturnsNotFound()
    {
        await using var factory = await CreateFactoryAsync();
        using var client = ClientFor(factory, AishaId);

        var response = await client.PostAsync("/listings/nope/photos", ImageContent(TestImages.Create(400, 300)));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Empty(factory.Storage.Keys(StorageBucket.Public));
    }

    [Fact]
    public async Task UploadStoresAWebpInThePublicBucketAndRecordsItInTheDatabase()
    {
        await using var factory = await CreateFactoryAsync();
        using var client = ClientFor(factory, AishaId);

        var response = await client.PostAsync(UploadUrl, ImageContent(TestImages.Create(3200, 2400)));
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var url = body.RootElement.GetProperty("url").GetString()!;
        var key = Assert.Single(factory.Storage.Keys(StorageBucket.Public));
        var stored = factory.Storage.Get(StorageBucket.Public, key)!;

        Assert.Equal($"https://img.test/{key}", url);
        Assert.StartsWith("listings/", key);
        Assert.EndsWith(".webp", key);
        Assert.Equal("image/webp", stored.ContentType);
        Assert.Equal("WEBP", Encoding.ASCII.GetString(stored.Content, 8, 4));
        Assert.Equal(1600, body.RootElement.GetProperty("width").GetInt32());
        Assert.Equal(1200, body.RootElement.GetProperty("height").GetInt32());

        using var scope = factory.Services.CreateScope();
        var photo = await scope.ServiceProvider.GetRequiredService<NooksDbContext>().ListingPhotos.SingleAsync();

        Assert.Equal(key, photo.StorageKey);
        Assert.Equal(stored.Content.Length, photo.SizeBytes);
        Assert.Equal(AishaId, photo.UploadedById);

        using var detail = JsonDocument.Parse(await client.GetStringAsync("/listings/alpha-grill-gardens"));

        Assert.Equal(url, detail.RootElement.GetProperty("photos")[0].GetProperty("url").GetString());
    }

    [Fact]
    public async Task NonImageUploadReturnsUnsupportedMediaTypeAndStoresNothing()
    {
        await using var factory = await CreateFactoryAsync();
        using var client = ClientFor(factory, AishaId);

        var response = await client.PostAsync(UploadUrl, ImageContent(Encoding.UTF8.GetBytes("not an image")));

        Assert.Equal(HttpStatusCode.UnsupportedMediaType, response.StatusCode);
        Assert.Empty(factory.Storage.Keys(StorageBucket.Public));
    }

    [Fact]
    public async Task OversizedUploadReturnsPayloadTooLarge()
    {
        await using var factory = await CreateFactoryAsync(new Dictionary<string, string>
        {
            ["PhotoUploadSettings:MaxBytes"] = "1000"
        });
        using var client = ClientFor(factory, AishaId);

        var response = await client.PostAsync(UploadUrl, ImageContent(TestImages.Create(1200, 900)));

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
        Assert.Empty(factory.Storage.Keys(StorageBucket.Public));
    }

    [Fact]
    public async Task OversizedUploadWithoutContentLengthReturnsPayloadTooLarge()
    {
        await using var factory = await CreateFactoryAsync(new Dictionary<string, string>
        {
            ["PhotoUploadSettings:MaxBytes"] = "1000"
        });
        using var client = ClientFor(factory, AishaId);

        using var content = new StreamContent(new UnbufferedStream(TestImages.Create(1200, 900)));
        content.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");

        var response = await client.PostAsync(UploadUrl, content);

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
        Assert.Empty(factory.Storage.Keys(StorageBucket.Public));
    }

    [Fact]
    public async Task ListingPhotoLimitReturnsConflict()
    {
        await using var factory = await CreateFactoryAsync(new Dictionary<string, string>
        {
            ["PhotoUploadSettings:MaxPhotosPerListing"] = "1"
        });
        using var client = ClientFor(factory, AishaId);

        var first = await client.PostAsync(UploadUrl, ImageContent(TestImages.Create(400, 300)));
        var second = await client.PostAsync(UploadUrl, ImageContent(TestImages.Create(400, 300)));

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        Assert.Single(factory.Storage.Keys(StorageBucket.Public));
    }

    [Fact]
    public async Task DailyUploadLimitIsPerUser()
    {
        await using var factory = await CreateFactoryAsync(new Dictionary<string, string>
        {
            ["PhotoUploadSettings:MaxUploadsPerUserPerDay"] = "1"
        });
        using var aisha = ClientFor(factory, AishaId);
        using var yusuf = ClientFor(factory, YusufId);

        var first = await aisha.PostAsync(UploadUrl, ImageContent(TestImages.Create(400, 300)));
        var second = await aisha.PostAsync(UploadUrl, ImageContent(TestImages.Create(400, 300)));
        var otherUser = await yusuf.PostAsync(UploadUrl, ImageContent(TestImages.Create(400, 300)));

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, second.StatusCode);
        Assert.Equal(HttpStatusCode.Created, otherUser.StatusCode);
    }

    [Fact]
    public async Task UploadIsRefusedWhenTheStorageBudgetIsSpent()
    {
        await using var factory = await CreateFactoryAsync(new Dictionary<string, string>
        {
            ["PhotoUploadSettings:TotalStorageLimitBytes"] = "1"
        });
        using var client = ClientFor(factory, AishaId);

        var first = await client.PostAsync(UploadUrl, ImageContent(TestImages.Create(400, 300)));
        var second = await client.PostAsync(UploadUrl, ImageContent(TestImages.Create(400, 300)));

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, second.StatusCode);
    }

    [Fact]
    public async Task UploaderCanDeleteTheirOwnPhotoAndItIsRemovedFromStorage()
    {
        await using var factory = await CreateFactoryAsync();
        using var client = ClientFor(factory, AishaId);
        var upload = await client.PostAsync(UploadUrl, ImageContent(TestImages.Create(400, 300)));
        using var body = JsonDocument.Parse(await upload.Content.ReadAsStringAsync());
        var photoId = body.RootElement.GetProperty("id").GetGuid();

        var response = await client.DeleteAsync($"{UploadUrl}/{photoId}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty(factory.Storage.Keys(StorageBucket.Public));

        using var scope = factory.Services.CreateScope();
        Assert.Empty(await scope.ServiceProvider.GetRequiredService<NooksDbContext>().ListingPhotos.ToListAsync());
    }

    [Fact]
    public async Task OtherUsersCannotDeleteAPhoto()
    {
        await using var factory = await CreateFactoryAsync();
        using var aisha = ClientFor(factory, AishaId);
        using var yusuf = ClientFor(factory, YusufId);
        var upload = await aisha.PostAsync(UploadUrl, ImageContent(TestImages.Create(400, 300)));
        using var body = JsonDocument.Parse(await upload.Content.ReadAsStringAsync());
        var photoId = body.RootElement.GetProperty("id").GetGuid();

        var forbidden = await yusuf.DeleteAsync($"{UploadUrl}/{photoId}");
        var missing = await yusuf.DeleteAsync($"{UploadUrl}/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.Single(factory.Storage.Keys(StorageBucket.Public));
    }
}

file sealed class UnbufferedStream : MemoryStream
{
    public UnbufferedStream(byte[] bytes)
        : base(bytes)
    {
    }

    public override bool CanSeek => false;

    public override long Length => throw new NotSupportedException();
}
