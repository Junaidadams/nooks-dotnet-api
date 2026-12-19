using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NooksApi.Data;
using NooksApi.Tests.Infrastructure;
using Xunit;

namespace NooksApi.Tests.Database;

[Collection(PostgresCollectionDefinition.Name)]
public class MigrationTests
{
    private readonly PostgisContainerFixture _postgres;

    public MigrationTests(PostgisContainerFixture postgres)
    {
        _postgres = postgres;
    }

    [Fact]
    public async Task MigrationsApplyCleanlyToEmptyDatabase()
    {
        await using var factory = new NooksApiFactory(await _postgres.CreateDatabaseAsync());
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<NooksDbContext>();

        var pendingMigrations = await dbContext.Database.GetPendingMigrationsAsync();
        var appliedMigrations = await dbContext.Database.GetAppliedMigrationsAsync();

        Assert.Empty(pendingMigrations);
        Assert.Equal(dbContext.Database.GetMigrations(), appliedMigrations);
    }

    [Fact]
    public async Task PostgisExtensionIsInstalled()
    {
        await using var factory = new NooksApiFactory(await _postgres.CreateDatabaseAsync());
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<NooksDbContext>();

        var extensions = await dbContext.Database
            .SqlQueryRaw<string>("SELECT extname AS \"Value\" FROM pg_extension WHERE extname = 'postgis'")
            .ToListAsync();

        Assert.Single(extensions);
    }
}
