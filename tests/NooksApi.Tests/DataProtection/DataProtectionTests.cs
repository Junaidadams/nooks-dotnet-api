using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NooksApi.Data;
using NooksApi.Tests.Infrastructure;
using Xunit;

namespace NooksApi.Tests.DataProtection;

[Collection(PostgresCollectionDefinition.Name)]
public class DataProtectionTests
{
    private const string Purpose = "data-protection-tests";
    private const string Payload = "survives a redeploy";

    private readonly PostgisContainerFixture _postgres;

    public DataProtectionTests(PostgisContainerFixture postgres)
    {
        _postgres = postgres;
    }

    [Fact]
    public async Task Keys_ArePersistedAndReadableByANewInstance()
    {
        var connectionString = await _postgres.CreateDatabaseAsync();
        string protectedPayload;

        await using (var first = new NooksApiFactory(connectionString))
        {
            protectedPayload = first.Services.GetRequiredService<IDataProtectionProvider>()
                .CreateProtector(Purpose)
                .Protect(Payload);

            using var scope = first.Services.CreateScope();
            var storedKeys = await scope.ServiceProvider.GetRequiredService<NooksDbContext>()
                .DataProtectionKeys.CountAsync();

            Assert.True(storedKeys >= 1);
        }

        await using var second = new NooksApiFactory(connectionString);

        var unprotected = second.Services.GetRequiredService<IDataProtectionProvider>()
            .CreateProtector(Purpose)
            .Unprotect(protectedPayload);

        Assert.Equal(Payload, unprotected);
    }
}
