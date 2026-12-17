using System.Text.Json.Serialization;
using FluentValidation;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NooksApi.BackgroundJobs;
using NooksApi.Constants;
using NooksApi.Data;
using NooksApi.Data.Entities;
using NooksApi.Endpoints.Listings;
using NooksApi.Extensions;
using NooksApi.Handlers;
using NooksApi.Options;
using NooksApi.Queues;
using NooksApi.Services;
using NooksApi.Services.Email;
using Resend;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.AddApiLogging();

builder.Services.AddCors(options =>
{
    options.AddPolicy(ConfigurationConstants.CorsPolicy, policy =>
    {
        policy.WithOrigins("http://localhost:5173", "http://localhost:5102", "https://www.nooks.co.za")
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

builder.Services.AddDbContext<NooksDbContext>(options =>
{
    options.UseNpgsql(builder.Configuration.GetConnectionString(ConfigurationConstants.DefaultConnectionString),
        npgsqlOptions => npgsqlOptions.UseNetTopologySuite());
    options.UseSnakeCaseNamingConvention();
});

builder.Services.Configure<NotificationSweeperSettings>(
    builder.Configuration.GetSection(nameof(NotificationSweeperSettings)));

builder.Services.AddSingleton<OutboxChannel>();
builder.Services.AddHostedService<MailProcessorService>();
builder.Services.AddHostedService<NotificationSweeperJob>();
builder.Services.AddScoped<NotificationService>();
builder.Services.AddScoped<ListingService>();

builder.Services.AddHttpClient<ResendClient>();
builder.Services.AddTransient<IResend, ResendClient>();
builder.Services.AddScoped<ResendEmailService>();

var resendSettings = builder.Configuration.TryGetSection<ResendSettings>();
builder.Services.Configure<ResendClientOptions>(o =>
{
    o.ApiToken = resendSettings.ApiKey;
    o.ThrowExceptions = true;
});

builder.Services.AddIdentity<AppUser, IdentityRole<Guid>>(options =>
{
    options.SignIn.RequireConfirmedEmail = true;
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
})
    .AddEntityFrameworkStores<NooksDbContext>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
        ? CookieSecurePolicy.SameAsRequest
        : CookieSecurePolicy.Always;
    options.SlidingExpiration = true;
    options.ExpireTimeSpan = TimeSpan.FromDays(7);
});

builder.Services.AddAuthorization();

builder.Services.AddOptions();
builder.Services.AddValidatorsFromAssemblyContaining<Program>();

builder.Services.AddExceptionHandler<ValidationExceptionHandler>();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddApiRateLimiting();
builder.Services.AddApiOpenApi();
builder.Services.AddHealthChecks();

var app = builder.Build();

if (Environment.GetEnvironmentVariable("NOOKS_SKIP_MIGRATIONS") != "true")
{
    using (var scope = app.Services.CreateScope())
    {
        var db = scope.ServiceProvider.GetRequiredService<NooksDbContext>();
        db.Database.Migrate();
    }
}

app.UseExceptionHandler();
app.UseCors(ConfigurationConstants.CorsPolicy);
app.UseAuthentication();
app.UseAuthorization();
app.UseSerilogRequestLogging();
app.UseRateLimiter();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "Nooks Api V1");
    });
}

app.MapHealthChecks("/health/live");
app.MapHealthChecks("/health/ready");
app.MapListings();

app.Run();
