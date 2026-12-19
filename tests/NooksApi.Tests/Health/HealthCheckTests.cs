using System.Net;
using NooksApi.Tests.Infrastructure;
using Xunit;

namespace NooksApi.Tests.Health;

[Collection(PostgresCollectionDefinition.Name)]
public class HealthCheckTests
{
    private const string UnreachableConnectionString =
        "Host=localhost;Port=1;Database=nooks;Username=postgres;Password=dev;Timeout=2";

    private readonly PostgisContainerFixture _postgres;

    public HealthCheckTests(PostgisContainerFixture postgres)
    {
        _postgres = postgres;
    }

    [Fact]
    public async Task HealthLiveReturnsOkWhenDatabaseIsUp()
    {
        await using var factory = new NooksApiFactory(await _postgres.CreateDatabaseAsync());
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/health/live");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task HealthReadyReturnsOkWhenDatabaseIsUp()
    {
        await using var factory = new NooksApiFactory(await _postgres.CreateDatabaseAsync());
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/health/ready");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task HealthLiveReturnsOkWhenDatabaseIsDown()
    {
        await using var factory = new NooksApiFactory(UnreachableConnectionString, skipMigrations: true);
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/health/live");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task HealthReadyReturnsServiceUnavailableWhenDatabaseIsDown()
    {
        await using var factory = new NooksApiFactory(UnreachableConnectionString, skipMigrations: true);
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/health/ready");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }
}
