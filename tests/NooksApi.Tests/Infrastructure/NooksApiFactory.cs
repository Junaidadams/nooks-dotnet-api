using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace NooksApi.Tests.Infrastructure;

public sealed class NooksApiFactory : WebApplicationFactory<Program>
{
    private readonly string _connectionString;
    private readonly bool _skipMigrations;

    public NooksApiFactory(string connectionString, bool skipMigrations = false)
    {
        _connectionString = connectionString;
        _skipMigrations = skipMigrations;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Default", _connectionString);
        builder.UseSetting("ResendSettings:ApiKey", "test-api-key");
        builder.UseSetting("NOOKS_SKIP_MIGRATIONS", _skipMigrations.ToString());
    }
}
