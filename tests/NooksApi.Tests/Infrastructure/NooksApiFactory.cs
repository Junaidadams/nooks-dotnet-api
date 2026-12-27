using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using NooksApi.Services.Geocoding;

namespace NooksApi.Tests.Infrastructure;

public sealed class NooksApiFactory : WebApplicationFactory<Program>
{
    private readonly string _connectionString;
    private readonly bool _skipMigrations;
    private readonly TimeProvider? _timeProvider;
    private readonly HttpMessageHandler? _nominatimHandler;

    public NooksApiFactory(
        string connectionString,
        bool skipMigrations = false,
        TimeProvider? timeProvider = null,
        HttpMessageHandler? nominatimHandler = null)
    {
        _connectionString = connectionString;
        _skipMigrations = skipMigrations;
        _timeProvider = timeProvider;
        _nominatimHandler = nominatimHandler;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Default", _connectionString);
        builder.UseSetting("ResendSettings:ApiKey", "test-api-key");
        builder.UseSetting("StorageSettings:AccountId", "test-account");
        builder.UseSetting("StorageSettings:AccessKeyId", "test-access-key");
        builder.UseSetting("StorageSettings:SecretAccessKey", "test-secret-key");
        builder.UseSetting("StorageSettings:PublicBaseUrl", "https://img.test");
        builder.UseSetting("NOOKS_SKIP_MIGRATIONS", _skipMigrations.ToString());
        builder.UseSetting("NominatimSettings:MinimumRequestIntervalMilliseconds", "0");

        builder.ConfigureTestServices(services =>
            services.AddAuthentication(options =>
            {
                options.DefaultScheme = TestAuthHandler.SchemeName;
                options.DefaultAuthenticateScheme = TestAuthHandler.SchemeName;
                options.DefaultChallengeScheme = TestAuthHandler.SchemeName;
            }).AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestAuthHandler.SchemeName, _ => { }));

        if (_timeProvider is not null)
        {
            builder.ConfigureTestServices(services => services.AddSingleton(_timeProvider));
        }

        if (_nominatimHandler is not null)
        {
            builder.ConfigureTestServices(services =>
                services.AddHttpClient<NominatimClient>().ConfigurePrimaryHttpMessageHandler(() => _nominatimHandler));
        }
    }
}
