using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using System.Web;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NooksApi.Data;
using NooksApi.Data.Entities;
using NooksApi.Tests.Infrastructure;
using Xunit;

namespace NooksApi.Tests.Auth;

[Collection(PostgresCollectionDefinition.Name)]
public partial class AuthTests
{
    private const string Email = "aisha@example.com";
    private const string Password = "correct horse battery";
    private const string NewPassword = "a brand new passphrase";

    private readonly PostgisContainerFixture _postgres;

    public AuthTests(PostgisContainerFixture postgres)
    {
        _postgres = postgres;
    }

    [GeneratedRegex("href=\"(?<url>[^\"]+)\"")]
    private static partial Regex LinkPattern();

    private async Task<NooksApiFactory> CreateFactoryAsync(bool useTestAuth = true) =>
        new(await _postgres.CreateDatabaseAsync(), useTestAuth: useTestAuth);

    private static HttpClient SecureClient(NooksApiFactory factory) =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

    private static Task<HttpResponseMessage> RegisterAsync(HttpClient client, string email = Email) =>
        client.PostAsJsonAsync("/auth/register", new { email, password = Password, displayName = "Aisha" });

    private static Task<HttpResponseMessage> LoginAsync(HttpClient client, string password = Password, string email = Email) =>
        client.PostAsJsonAsync("/auth/login", new { email, password });

    private static async Task<List<Notification>> EmailsToAsync(NooksApiFactory factory, string email)
    {
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<NooksDbContext>();

        return await dbContext.Notifications
            .Where(x => x.RecipientEmail == email)
            .OrderBy(x => x.CreatedAt)
            .ToListAsync();
    }

    private static (string UserId, string Token) ReadLink(Notification notification)
    {
        var url = HttpUtility.HtmlDecode(LinkPattern().Match(notification.Message).Groups["url"].Value);
        var query = HttpUtility.ParseQueryString(new Uri(url).Query);

        return (query["userId"]!, query["token"]!);
    }

    private static async Task ConfirmAsync(NooksApiFactory factory, HttpClient client, string email = Email)
    {
        var (userId, token) = ReadLink((await EmailsToAsync(factory, email)).Last());
        var response = await client.PostAsJsonAsync("/auth/confirm-email", new { userId, token });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task Register_CreatesUnconfirmedUserAndQueuesConfirmationEmail()
    {
        await using var factory = await CreateFactoryAsync();
        var client = factory.CreateClient();

        var response = await RegisterAsync(client);

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);

        using var scope = factory.Services.CreateScope();
        var user = await scope.ServiceProvider.GetRequiredService<NooksDbContext>().Users.SingleAsync();
        Assert.Equal(Email, user.Email);
        Assert.Equal("Aisha", user.DisplayName);
        Assert.False(user.EmailConfirmed);

        var emails = await EmailsToAsync(factory, Email);
        var notification = Assert.Single(emails);
        Assert.StartsWith("https://nooks.test/verify-email?userId=", HttpUtility.HtmlDecode(LinkPattern().Match(notification.Message).Groups["url"].Value));
    }

    [Theory]
    [InlineData("not-an-email", "correct horse battery", "Aisha")]
    [InlineData("aisha@example.com", "short", "Aisha")]
    [InlineData("aisha@example.com", "correct horse battery", "")]
    public async Task Register_InvalidInput_ReturnsValidationProblem(string email, string password, string displayName)
    {
        await using var factory = await CreateFactoryAsync();

        var response = await factory.CreateClient()
            .PostAsJsonAsync("/auth/register", new { email, password, displayName });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(await EmailsToAsync(factory, email));
    }

    [Fact]
    public async Task Register_ExistingConfirmedEmail_LooksIdenticalAndSendsNothing()
    {
        await using var factory = await CreateFactoryAsync();
        var client = factory.CreateClient();

        await RegisterAsync(client);
        await ConfirmAsync(factory, client);

        var response = await RegisterAsync(client);

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.Single(await EmailsToAsync(factory, Email));

        using var scope = factory.Services.CreateScope();
        Assert.Equal(1, await scope.ServiceProvider.GetRequiredService<NooksDbContext>().Users.CountAsync());
    }

    [Fact]
    public async Task ConfirmEmail_InvalidToken_Returns400AndStaysUnconfirmed()
    {
        await using var factory = await CreateFactoryAsync();
        var client = factory.CreateClient();
        await RegisterAsync(client);
        var (userId, _) = ReadLink((await EmailsToAsync(factory, Email)).Single());

        var response = await client.PostAsJsonAsync("/auth/confirm-email", new { userId, token = "bm90LWEtdG9rZW4" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        using var scope = factory.Services.CreateScope();
        Assert.False((await scope.ServiceProvider.GetRequiredService<NooksDbContext>().Users.SingleAsync()).EmailConfirmed);
    }

    [Fact]
    public async Task ResendConfirmation_SendsOnlyForUnconfirmedUsers()
    {
        await using var factory = await CreateFactoryAsync();
        var client = factory.CreateClient();
        await RegisterAsync(client);

        var unknown = await client.PostAsJsonAsync("/auth/resend-confirmation", new { email = "nobody@example.com" });
        var unconfirmed = await client.PostAsJsonAsync("/auth/resend-confirmation", new { email = Email });

        Assert.Equal(HttpStatusCode.Accepted, unknown.StatusCode);
        Assert.Equal(HttpStatusCode.Accepted, unconfirmed.StatusCode);
        Assert.Empty(await EmailsToAsync(factory, "nobody@example.com"));
        Assert.Equal(2, (await EmailsToAsync(factory, Email)).Count);

        await ConfirmAsync(factory, client);
        await client.PostAsJsonAsync("/auth/resend-confirmation", new { email = Email });

        Assert.Equal(2, (await EmailsToAsync(factory, Email)).Count);
    }

    [Fact]
    public async Task Login_BeforeConfirmation_Returns403()
    {
        await using var factory = await CreateFactoryAsync();
        var client = SecureClient(factory);
        await RegisterAsync(client);

        var response = await LoginAsync(client);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.False(response.Headers.Contains("Set-Cookie"));
    }

    [Fact]
    public async Task Login_WrongPasswordOrUnknownEmail_Returns401()
    {
        await using var factory = await CreateFactoryAsync();
        var client = SecureClient(factory);
        await RegisterAsync(client);
        await ConfirmAsync(factory, client);

        var wrongPassword = await LoginAsync(client, "not the password");
        var unknownEmail = await LoginAsync(client, email: "nobody@example.com");

        Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, unknownEmail.StatusCode);
    }

    [Fact]
    public async Task Login_AfterConfirmation_SetsCookieThatAuthenticatesMe()
    {
        await using var factory = await CreateFactoryAsync(useTestAuth: false);
        var client = SecureClient(factory);
        await RegisterAsync(client);
        await ConfirmAsync(factory, client);

        var anonymous = await client.GetAsync("/me");
        var login = await LoginAsync(client);
        var me = await client.GetAsync("/me");

        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, login.StatusCode);
        Assert.Contains(login.Headers.GetValues("Set-Cookie"), x => x.Contains("httponly", StringComparison.OrdinalIgnoreCase));
        Assert.Equal(HttpStatusCode.OK, me.StatusCode);

        var profile = await me.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>();
        Assert.Equal(Email, profile.GetProperty("email").GetString());
        Assert.Equal("Aisha", profile.GetProperty("displayName").GetString());
    }

    [Fact]
    public async Task Logout_ClearsTheSession()
    {
        await using var factory = await CreateFactoryAsync(useTestAuth: false);
        var client = SecureClient(factory);
        await RegisterAsync(client);
        await ConfirmAsync(factory, client);
        await LoginAsync(client);

        var logout = await client.PostAsync("/auth/logout", null);
        var me = await client.GetAsync("/me");

        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, me.StatusCode);
    }

    [Fact]
    public async Task Login_AfterFiveFailures_LocksTheAccount()
    {
        await using var factory = await CreateFactoryAsync();
        var client = SecureClient(factory);
        await RegisterAsync(client);
        await ConfirmAsync(factory, client);

        for (var attempt = 0; attempt < 5; attempt++)
        {
            await LoginAsync(client, "wrong password");
        }

        var response = await LoginAsync(client);

        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
    }

    [Fact]
    public async Task ForgotPassword_SendsEmailOnlyForKnownUsersButAlwaysAccepts()
    {
        await using var factory = await CreateFactoryAsync();
        var client = factory.CreateClient();
        await RegisterAsync(client);
        await ConfirmAsync(factory, client);

        var known = await client.PostAsJsonAsync("/auth/forgot-password", new { email = Email });
        var unknown = await client.PostAsJsonAsync("/auth/forgot-password", new { email = "nobody@example.com" });

        Assert.Equal(HttpStatusCode.Accepted, known.StatusCode);
        Assert.Equal(HttpStatusCode.Accepted, unknown.StatusCode);
        Assert.Equal(2, (await EmailsToAsync(factory, Email)).Count);
        Assert.Empty(await EmailsToAsync(factory, "nobody@example.com"));
    }

    [Fact]
    public async Task ResetPassword_ChangesPasswordAndTokenWorksOnce()
    {
        await using var factory = await CreateFactoryAsync();
        var client = SecureClient(factory);
        await RegisterAsync(client);
        await ConfirmAsync(factory, client);
        await client.PostAsJsonAsync("/auth/forgot-password", new { email = Email });
        var (userId, token) = ReadLink((await EmailsToAsync(factory, Email)).Last());

        var reset = await client.PostAsJsonAsync("/auth/reset-password", new { userId, token, newPassword = NewPassword });
        var reuse = await client.PostAsJsonAsync("/auth/reset-password", new { userId, token, newPassword = "another passphrase" });
        var oldLogin = await LoginAsync(client);
        var newLogin = await LoginAsync(client, NewPassword);

        Assert.Equal(HttpStatusCode.NoContent, reset.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, reuse.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, oldLogin.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, newLogin.StatusCode);
    }

    [Fact]
    public async Task ResetPassword_BadTokenOrWeakPassword_Returns400()
    {
        await using var factory = await CreateFactoryAsync();
        var client = factory.CreateClient();
        await RegisterAsync(client);
        await ConfirmAsync(factory, client);
        await client.PostAsJsonAsync("/auth/forgot-password", new { email = Email });
        var (userId, token) = ReadLink((await EmailsToAsync(factory, Email)).Last());

        var badToken = await client.PostAsJsonAsync("/auth/reset-password", new { userId, token = "bm90LWEtdG9rZW4", newPassword = NewPassword });
        var weak = await client.PostAsJsonAsync("/auth/reset-password", new { userId, token, newPassword = "short" });

        Assert.Equal(HttpStatusCode.BadRequest, badToken.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, weak.StatusCode);
    }

    [Fact]
    public async Task ResetPassword_ForUnconfirmedUser_ConfirmsTheEmail()
    {
        await using var factory = await CreateFactoryAsync();
        var client = SecureClient(factory);
        await RegisterAsync(client);
        await client.PostAsJsonAsync("/auth/forgot-password", new { email = Email });
        var (userId, token) = ReadLink((await EmailsToAsync(factory, Email)).Last());

        var reset = await client.PostAsJsonAsync("/auth/reset-password", new { userId, token, newPassword = NewPassword });
        var login = await LoginAsync(client, NewPassword);

        Assert.Equal(HttpStatusCode.NoContent, reset.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, login.StatusCode);
    }
}
