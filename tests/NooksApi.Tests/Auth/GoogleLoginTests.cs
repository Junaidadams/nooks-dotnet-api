using System.Net;
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NooksApi.Data;
using NooksApi.Data.Entities;
using NooksApi.Data.Enums;
using NooksApi.Helpers;
using NooksApi.Services.Auth;
using NooksApi.Tests.Infrastructure;
using Xunit;

namespace NooksApi.Tests.Auth;

[Collection(PostgresCollectionDefinition.Name)]
public class GoogleLoginTests
{
    private const string Email = "yusuf@example.com";
    private const string ProviderKey = "google-subject-123";

    private readonly PostgisContainerFixture _postgres;

    public GoogleLoginTests(PostgisContainerFixture postgres)
    {
        _postgres = postgres;
    }

    private static HttpClient NoRedirectClient(NooksApiFactory factory) =>
        factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("https://localhost")
        });

    private static ExternalLoginInfo CreateInfo(string? email = Email, string? name = "Yusuf Adams", string verified = "true", string providerKey = ProviderKey)
    {
        var claims = new List<Claim> { new("urn:google:email_verified", verified) };

        if (email is not null)
        {
            claims.Add(new Claim(ClaimTypes.Email, email));
        }

        if (name is not null)
        {
            claims.Add(new Claim(ClaimTypes.Name, name));
        }

        return new ExternalLoginInfo(new ClaimsPrincipal(new ClaimsIdentity(claims, "Google")), "Google", providerKey, "Google");
    }

    [Fact]
    public async Task GoogleLogin_RedirectsToGoogleWithOurClientAndCallback()
    {
        await using var factory = new NooksApiFactory(await _postgres.CreateDatabaseAsync());

        var response = await NoRedirectClient(factory).GetAsync("/auth/google?returnUrl=/listings/alpha");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        var location = response.Headers.Location!.ToString();
        Assert.StartsWith("https://accounts.google.com/o/oauth2/v2/auth", location);
        Assert.Contains("client_id=test-google-client-id", location);
        Assert.Contains(Uri.EscapeDataString("https://localhost/signin-google"), location);
    }

    [Fact]
    public async Task GoogleLogin_WithoutCredentials_Returns404()
    {
        var settings = new Dictionary<string, string> { ["GoogleAuthSettings:ClientId"] = "" };
        await using var factory = new NooksApiFactory(await _postgres.CreateDatabaseAsync(), settings: settings);

        var response = await NoRedirectClient(factory).GetAsync("/auth/google");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GoogleCallback_WithoutAnExternalSession_RedirectsToLoginWithError()
    {
        await using var factory = new NooksApiFactory(await _postgres.CreateDatabaseAsync());

        var response = await NoRedirectClient(factory).GetAsync("/auth/google/callback");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("https://nooks.test/login?error=google_failed", response.Headers.Location!.ToString());
    }

    [Theory]
    [InlineData("/listings/alpha-grill-gardens", "/listings/alpha-grill-gardens")]
    [InlineData("/me/likes?page=2", "/me/likes?page=2")]
    [InlineData(null, "/")]
    [InlineData("", "/")]
    [InlineData("https://evil.example", "/")]
    [InlineData("//evil.example", "/")]
    [InlineData("/\\evil.example", "/")]
    [InlineData("listings", "/")]
    public void ReturnPath_OnlyAllowsLocalPaths(string? input, string expected)
    {
        Assert.Equal(expected, ReturnPath.Sanitize(input));
    }

    [Fact]
    public async Task NewGoogleUser_IsCreatedConfirmedWithDisplayNameAndLinked()
    {
        await using var factory = new NooksApiFactory(await _postgres.CreateDatabaseAsync());
        using var scope = factory.Services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<AuthService>();

        var result = await service.ResolveGoogleUserAsync(CreateInfo());

        Assert.Equal(ExternalLoginStatus.Succeeded, result.Status);
        Assert.Equal(Email, result.User!.Email);
        Assert.True(result.User.EmailConfirmed);
        Assert.Equal("Yusuf Adams", result.User.DisplayName);

        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        Assert.False(await userManager.HasPasswordAsync(result.User));
        Assert.Single(await userManager.GetLoginsAsync(result.User));
    }

    [Fact]
    public async Task ReturningGoogleUser_ResolvesToTheSameAccount()
    {
        await using var factory = new NooksApiFactory(await _postgres.CreateDatabaseAsync());
        using var scope = factory.Services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<AuthService>();

        var first = await service.ResolveGoogleUserAsync(CreateInfo());
        var second = await service.ResolveGoogleUserAsync(CreateInfo(email: "changed@example.com"));

        Assert.Equal(ExternalLoginStatus.Succeeded, second.Status);
        Assert.Equal(first.User!.Id, second.User!.Id);
        Assert.Equal(1, await scope.ServiceProvider.GetRequiredService<NooksDbContext>().Users.CountAsync());
    }

    [Fact]
    public async Task GoogleLogin_LinksToAnExistingConfirmedAccountWithTheSameEmail()
    {
        await using var factory = new NooksApiFactory(await _postgres.CreateDatabaseAsync());
        using var scope = factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var existing = new AppUser { UserName = Email, Email = Email, EmailConfirmed = true, DisplayName = "Yusuf" };
        await userManager.CreateAsync(existing, "correct horse battery");

        var result = await scope.ServiceProvider.GetRequiredService<AuthService>().ResolveGoogleUserAsync(CreateInfo());

        Assert.Equal(ExternalLoginStatus.Succeeded, result.Status);
        Assert.Equal(existing.Id, result.User!.Id);
        Assert.Equal("Yusuf", result.User.DisplayName);
        Assert.True(await userManager.HasPasswordAsync(result.User));
    }

    [Fact]
    public async Task GoogleLogin_ForAnUnconfirmedAccount_ConfirmsItAndRemovesTheSquattersPassword()
    {
        await using var factory = new NooksApiFactory(await _postgres.CreateDatabaseAsync());
        using var scope = factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var squatted = new AppUser { UserName = Email, Email = Email, EmailConfirmed = false };
        await userManager.CreateAsync(squatted, "attackers password");
        var stampBefore = squatted.SecurityStamp;

        var result = await scope.ServiceProvider.GetRequiredService<AuthService>().ResolveGoogleUserAsync(CreateInfo());

        Assert.Equal(ExternalLoginStatus.Succeeded, result.Status);
        Assert.True(result.User!.EmailConfirmed);
        Assert.False(await userManager.HasPasswordAsync(result.User));
        Assert.NotEqual(stampBefore, result.User.SecurityStamp);
    }

    [Theory]
    [InlineData("false", Email)]
    [InlineData("true", null)]
    public async Task GoogleLogin_WithoutAVerifiedEmail_IsRefused(string verified, string? email)
    {
        await using var factory = new NooksApiFactory(await _postgres.CreateDatabaseAsync());
        using var scope = factory.Services.CreateScope();

        var result = await scope.ServiceProvider.GetRequiredService<AuthService>()
            .ResolveGoogleUserAsync(CreateInfo(email: email, verified: verified));

        Assert.Equal(ExternalLoginStatus.EmailNotVerified, result.Status);
        Assert.Equal(0, await scope.ServiceProvider.GetRequiredService<NooksDbContext>().Users.CountAsync());
    }

    [Fact]
    public async Task GoogleLogin_ForALockedOutUser_IsRefused()
    {
        await using var factory = new NooksApiFactory(await _postgres.CreateDatabaseAsync());
        using var scope = factory.Services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<AuthService>();
        var created = await service.ResolveGoogleUserAsync(CreateInfo());
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        await userManager.SetLockoutEndDateAsync(created.User!, DateTimeOffset.UtcNow.AddHours(1));

        var result = await service.ResolveGoogleUserAsync(CreateInfo());

        Assert.Equal(ExternalLoginStatus.LockedOut, result.Status);
    }
}
