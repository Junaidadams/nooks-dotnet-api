using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NooksApi.Data;
using NooksApi.Tests.Infrastructure;
using Xunit;

namespace NooksApi.Tests.Geocoding;

[Collection(PostgresCollectionDefinition.Name)]
public class GeocodeTests
{
    private const string SearchResponse = """
        [{"lat":"-33.9301","lon":"18.4170","display_name":"12, Kloof Street, Gardens, Cape Town, Western Cape, 8001, South Africa","address":{"house_number":"12","road":"Kloof Street","suburb":"Gardens","city":"Cape Town","postcode":"8001"}}]
        """;

    private const string ReverseResponse = """
        {"lat":"-33.9301","lon":"18.4170","display_name":"12, Kloof Street, Gardens, Cape Town, South Africa","address":{"house_number":"12","road":"Kloof Street","neighbourhood":"Gardens","town":"Cape Town"}}
        """;

    private const string NothingFoundResponse = """{"error":"Unable to geocode"}""";

    private readonly PostgisContainerFixture _postgres;

    public GeocodeTests(PostgisContainerFixture postgres)
    {
        _postgres = postgres;
    }

    private async Task<NooksApiFactory> CreateFactoryAsync(StubHttpMessageHandler handler)
        => new(await _postgres.CreateDatabaseAsync(), nominatimHandler: handler);

    [Fact]
    public async Task SearchReturnsMappedResults()
    {
        var handler = new StubHttpMessageHandler(SearchResponse);
        await using var factory = await CreateFactoryAsync(handler);
        using var client = factory.CreateClient();

        using var document = JsonDocument.Parse(await client.GetStringAsync("/geocode/search?q=kloof street"));
        var result = document.RootElement[0];

        Assert.Equal("12 Kloof Street", result.GetProperty("addressLine").GetString());
        Assert.Equal("Gardens", result.GetProperty("suburb").GetString());
        Assert.Equal("Cape Town", result.GetProperty("city").GetString());
        Assert.Equal("8001", result.GetProperty("postcode").GetString());
        Assert.Equal(-33.9301, result.GetProperty("latitude").GetDouble());
        Assert.Equal(18.4170, result.GetProperty("longitude").GetDouble());
    }

    [Fact]
    public async Task SearchSendsUserAgentAndRestrictsToSouthAfrica()
    {
        var handler = new StubHttpMessageHandler(SearchResponse);
        await using var factory = await CreateFactoryAsync(handler);
        using var client = factory.CreateClient();

        await client.GetAsync("/geocode/search?q=kloof street");

        var request = Assert.Single(handler.Requests);
        Assert.Contains("Nooks/1.0", request.UserAgent);
        Assert.Contains("countrycodes=za", request.Uri.Query);
        Assert.Contains("q=kloof%20street", request.Uri.Query);
    }

    [Fact]
    public async Task SearchCachesResultsAndNormalizesTheQuery()
    {
        var handler = new StubHttpMessageHandler(SearchResponse);
        await using var factory = await CreateFactoryAsync(handler);
        using var client = factory.CreateClient();

        await client.GetAsync("/geocode/search?q=Kloof%20%20Street");
        await client.GetAsync("/geocode/search?q=%20kloof%20street%20");

        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<NooksDbContext>();

        Assert.Single(handler.Requests);
        Assert.Equal(1, await dbContext.GeocodeCacheEntries.CountAsync());
    }

    [Fact]
    public async Task ReverseReturnsTheAddress()
    {
        var handler = new StubHttpMessageHandler(ReverseResponse);
        await using var factory = await CreateFactoryAsync(handler);
        using var client = factory.CreateClient();

        using var document = JsonDocument.Parse(await client.GetStringAsync("/geocode/reverse?latitude=-33.9301&longitude=18.417"));

        Assert.Equal("Gardens", document.RootElement.GetProperty("suburb").GetString());
        Assert.Equal("Cape Town", document.RootElement.GetProperty("city").GetString());
    }

    [Fact]
    public async Task ReverseReturnsNotFoundAndCachesWhenNothingIsFound()
    {
        var handler = new StubHttpMessageHandler(NothingFoundResponse);
        await using var factory = await CreateFactoryAsync(handler);
        using var client = factory.CreateClient();

        var first = await client.GetAsync("/geocode/reverse?latitude=-33.9&longitude=18.4");
        var second = await client.GetAsync("/geocode/reverse?latitude=-33.9&longitude=18.4");

        Assert.Equal(HttpStatusCode.NotFound, first.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, second.StatusCode);
        Assert.Single(handler.Requests);
    }

    [Fact]
    public async Task UpstreamFailureReturnsBadGateway()
    {
        var handler = new StubHttpMessageHandler("{}", HttpStatusCode.InternalServerError);
        await using var factory = await CreateFactoryAsync(handler);
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/geocode/search?q=kloof street");

        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
    }

    [Theory]
    [InlineData("/geocode/search?q=ab")]
    [InlineData("/geocode/reverse?latitude=95&longitude=18")]
    [InlineData("/geocode/reverse?latitude=-33&longitude=200")]
    public async Task InvalidRequestsReturnBadRequestWithoutCallingNominatim(string url)
    {
        var handler = new StubHttpMessageHandler(SearchResponse);
        await using var factory = await CreateFactoryAsync(handler);
        using var client = factory.CreateClient();

        var response = await client.GetAsync(url);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(handler.Requests);
    }
}
