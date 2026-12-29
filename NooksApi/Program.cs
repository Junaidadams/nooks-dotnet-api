using System.Text.Json.Serialization;
using FluentValidation;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NooksApi.BackgroundJobs;
using NooksApi.Constants;
using NooksApi.Data;
using NooksApi.Data.Entities;
using NooksApi.Data.Interceptors;
using NooksApi.Data.Seeders;
using NooksApi.Endpoints.Auth;
using NooksApi.Endpoints.Geocoding;
using NooksApi.Endpoints.Likes;
using NooksApi.Endpoints.Listings;
using NooksApi.Endpoints.Photos;
using NooksApi.Endpoints.Users;
using NooksApi.Extensions;
using NooksApi.Handlers;
using NooksApi.Helpers;
using NooksApi.Options;
using NooksApi.Queues;
using NooksApi.Services.Auth;
using NooksApi.Services.Email;
using NooksApi.Services.Geocoding;
using NooksApi.Services.Likes;
using NooksApi.Services.Listings;
using NooksApi.Services.Photos;
using Resend;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.AddApiLogging();

var corsSettings = builder.Configuration.TryGetSection<CorsSettings>();
builder.Services.AddCors(options =>
{
    options.AddPolicy(ConfigurationConstants.CorsPolicy, policy =>
    {
        policy.WithOrigins(corsSettings.AllowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<UpdatedAtInterceptor>();
builder.Services.AddDbContext<NooksDbContext>((serviceProvider, options) =>
{
    options.UseNpgsql(builder.Configuration.GetConnectionString(ConfigurationConstants.DefaultConnectionString),
        npgsqlOptions => npgsqlOptions.UseNetTopologySuite());
    options.UseSnakeCaseNamingConvention();
    options.AddInterceptors(serviceProvider.GetRequiredService<UpdatedAtInterceptor>());
});

var nominatimSettings = builder.Configuration.TryGetSection<NominatimSettings>();
builder.Services.Configure<NominatimSettings>(builder.Configuration.GetSection(nameof(NominatimSettings)));
builder.Services.AddSingleton<NominatimThrottle>();
builder.Services.AddHttpClient<NominatimClient>(client =>
{
    client.BaseAddress = new Uri(nominatimSettings.BaseUrl);
    client.DefaultRequestHeaders.UserAgent.ParseAdd(nominatimSettings.UserAgent);
    client.Timeout = TimeSpan.FromSeconds(10);
});
builder.Services.AddScoped<GeocodingService>();

builder.Services.Configure<NotificationSweeperSettings>(
    builder.Configuration.GetSection(nameof(NotificationSweeperSettings)));

builder.Services.AddSingleton<OutboxChannel>();
builder.Services.AddHostedService<MailProcessorService>();
builder.Services.AddHostedService<NotificationSweeperJob>();
builder.Services.AddScoped<NotificationService>();
builder.Services.AddScoped<ListingService>();
builder.Services.AddScoped<SlugService>();
builder.Services.AddScoped<ListingLikeService>();

builder.Services.AddHttpClient<ResendClient>();
builder.Services.AddTransient<IResend, ResendClient>();
builder.Services.AddScoped<ResendEmailService>();

builder.Services.AddApiStorage(builder.Configuration);
builder.Services.Configure<PhotoUploadSettings>(builder.Configuration.GetSection(nameof(PhotoUploadSettings)));
builder.Services.AddSingleton<PhotoProcessor>();
builder.Services.AddScoped<ListingPhotoService>();

var resendSettings = builder.Configuration.TryGetSection<ResendSettings>();
builder.Services.Configure<ResendClientOptions>(o =>
{
    o.ApiToken = resendSettings.ApiKey;
    o.ThrowExceptions = true;
});

builder.Services.AddDataProtection()
    .SetApplicationName(ConfigurationConstants.DataProtectionApplicationName)
    .PersistKeysToDbContext<NooksDbContext>();

builder.Configuration.TryGetSection<AuthSettings>();
builder.Services.Configure<AuthSettings>(builder.Configuration.GetSection(nameof(AuthSettings)));
builder.Services.AddScoped<AuthService>();

builder.Services.AddIdentity<AppUser, IdentityRole<Guid>>(options =>
{
    options.User.RequireUniqueEmail = true;
    options.Password.RequiredLength = AuthConstants.MinPasswordLength;
    options.Password.RequireDigit = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireNonAlphanumeric = false;
    options.SignIn.RequireConfirmedEmail = true;
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
})
    .AddEntityFrameworkStores<NooksDbContext>()
    .AddDefaultTokenProviders();

builder.Services.AddApiGoogleAuthentication(builder.Configuration);

builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
        ? CookieSecurePolicy.SameAsRequest
        : CookieSecurePolicy.Always;
    options.SlidingExpiration = true;
    options.ExpireTimeSpan = TimeSpan.FromDays(7);

    options.Events.OnRedirectToLogin = context =>
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
    };

    options.Events.OnRedirectToAccessDenied = context =>
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    };
});

builder.Services.AddAuthorization();

builder.Services.AddOptions();
builder.Services.AddValidatorsFromAssemblyContaining<Program>();

builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddApiRateLimiting();
builder.Services.AddApiOpenApi();
builder.Services.AddApiForwardedHeaders();
builder.Services.AddHealthChecks()
    .AddDbContextCheck<NooksDbContext>(tags: [HealthCheckConstants.Ready]);

var app = builder.Build();

if (!app.Configuration.GetValue<bool>("NOOKS_SKIP_MIGRATIONS"))
{
    using (var scope = app.Services.CreateScope())
    {
        var db = scope.ServiceProvider.GetRequiredService<NooksDbContext>();
        db.Database.Migrate();
        await CertifierSeeder.SeedAsync(db);

        if (app.Environment.IsDevelopment())
        {
            await ListingSeeder.SeedAsync(db);
        }
    }
}

app.UseForwardedHeaders();
app.UseExceptionHandler();
app.UseSerilogRequestLogging();
app.UseCors(ConfigurationConstants.CorsPolicy);
app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "Nooks Api V1");
    });
}

app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = check => check.Tags.Contains(HealthCheckConstants.Ready) });
app.MapAuth();
app.MapUsers();
app.MapListings();
app.MapLikes();
app.MapPhotos();
app.MapGeocoding();

app.Run();
