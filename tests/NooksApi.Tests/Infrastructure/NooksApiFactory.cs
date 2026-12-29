using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Resend;
using NooksApi.Services.Geocoding;
using NooksApi.Services.Storage;

namespace NooksApi.Tests.Infrastructure;

public sealed class NooksApiFactory : WebApplicationFactory<Program>
{
    private readonly string _connectionString;
    private readonly bool _skipMigrations;
    private readonly TimeProvider? _timeProvider;
    private readonly HttpMessageHandler? _nominatimHandler;
    private readonly IReadOnlyDictionary<string, string>? _settings;
    private readonly bool _useTestAuth;

    public InMemoryStorageService Storage { get; } = new();

    public NooksApiFactory(
        string connectionString,
        bool skipMigrations = false,
        TimeProvider? timeProvider = null,
        HttpMessageHandler? nominatimHandler = null,
        IReadOnlyDictionary<string, string>? settings = null,
        bool useTestAuth = true)
    {
        _useTestAuth = useTestAuth;
        _settings = settings;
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
        builder.UseSetting("AuthSettings:FrontendBaseUrl", "https://nooks.test");
        builder.UseSetting("GoogleAuthSettings:ClientId", "test-google-client-id");
        builder.UseSetting("GoogleAuthSettings:ClientSecret", "test-google-client-secret");
        builder.UseSetting("StorageSettings:AccountId", "test-account");
        builder.UseSetting("StorageSettings:AccessKeyId", "test-access-key");
        builder.UseSetting("StorageSettings:SecretAccessKey", "test-secret-key");
        builder.UseSetting("StorageSettings:PublicBaseUrl", "https://img.test");
        builder.UseSetting("NOOKS_SKIP_MIGRATIONS", _skipMigrations.ToString());
        builder.UseSetting("NominatimSettings:MinimumRequestIntervalMilliseconds", "0");

        foreach (var (key, value) in _settings ?? new Dictionary<string, string>())
        {
            builder.UseSetting(key, value);
        }

        if (_useTestAuth)
        {
            builder.ConfigureTestServices(services =>
                services.AddAuthentication(options =>
                {
                    options.DefaultScheme = TestAuthHandler.SchemeName;
                    options.DefaultAuthenticateScheme = TestAuthHandler.SchemeName;
                    options.DefaultChallengeScheme = TestAuthHandler.SchemeName;
                }).AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestAuthHandler.SchemeName, _ => { }));
        }

        builder.ConfigureTestServices(services =>
            services.AddHttpClient<ResendClient>().ConfigurePrimaryHttpMessageHandler(() =>
                new StubHttpMessageHandler($"{{\"id\":\"{Guid.NewGuid()}\"}}")));

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IStorageService>();
            services.AddSingleton<IStorageService>(Storage);
        });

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
