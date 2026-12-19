using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace NooksApi.Tests.Infrastructure;

public sealed class NooksApiFactory : WebApplicationFactory<Program>
{
    private readonly string _connectionString;
    private readonly bool _skipMigrations;
    private readonly TimeProvider? _timeProvider;

    public NooksApiFactory(string connectionString, bool skipMigrations = false, TimeProvider? timeProvider = null)
    {
        _connectionString = connectionString;
        _skipMigrations = skipMigrations;
        _timeProvider = timeProvider;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Default", _connectionString);
        builder.UseSetting("ResendSettings:ApiKey", "test-api-key");
        builder.UseSetting("NOOKS_SKIP_MIGRATIONS", _skipMigrations.ToString());

        if (_timeProvider is not null)
        {
            builder.ConfigureTestServices(services => services.AddSingleton(_timeProvider));
        }
    }
}
