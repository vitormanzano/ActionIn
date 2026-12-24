using System.Net;
using System.Net.Http.Json;
using ActionIn.Authentication.Application.Dtos;
using ActionIn.Authentication.Data;
using ActionIn.Authentication.Domain.Aggregates;
using ActionIn.Authentication.Domain.Errors;
using ActionIn.Authentication.Domain.ValueObjects;
using ActionIn.Core.DomainObjects;
using ActionIn.Core.Results;
using ActionIn.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.Net.Http.Headers;

namespace ActionIn.IntegrationTests.Authentication.Logout;

[Collection(PostgreSqlCollection.Name)]
public sealed class LogoutTest(PostgreSqlFixture postgres) : IAsyncLifetime
{
    private const string RegisterAccountUrl = "/api/v1/auth/register";
    private const string LoginUrl = "/api/v1/auth/login";
    private const string RefreshUrl = "/api/v1/auth/refresh";
    private const string LogoutUrl = "/api/v1/auth/logout";
    private const string ProblemJson = "application/problem+json";
    private const string RefreshCookieName = "refresh-token";
    private const string Password = "Secret123";
    private const string Alice = "alice";
    private const string Bruno = "bruno";
    private readonly IntegrationTestWebAppFactory _factory = new(postgres.ConnectionString);

    public Task InitializeAsync() => postgres.CleanTableAccountsAsync();

    public async Task DisposeAsync() => await _factory.DisposeAsync();

    [Fact]
    public async Task Logout_WithValidSession_RevokesTokenAndClearsCookie()
    {
        HttpClient client = CreateClient();
        await RegisterAccountAsync(client, Alice);
        Session session = await LoginAsync(client, Alice);

        HttpResponseMessage response = await LogoutAsync(client, session.AccessToken, session.RefreshToken);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        RefreshTokenCookieHelper.AssertRefreshTokenCookieCleared(response);

        // The database is the proof: a 204 alone would pass even if the revocation was never saved.
        RefreshToken stored = Assert.Single(await GetRefreshTokensAsync(Alice));
        Assert.NotNull(stored.RevokedAt);

        HttpResponseMessage refresh = await RefreshAsync(client, session.RefreshToken);
        await AssertUnauthorizedAsync(refresh, AuthenticationErrors.RefreshToken.AlreadyRevoked);
    }

    [Fact]
    public async Task Logout_WithRotatedToken_RevokesTheActiveTokenOfItsFamily()
    {
        HttpClient client = CreateClient();
        await RegisterAccountAsync(client, Alice);
        Session session = await LoginAsync(client, Alice);

        HttpResponseMessage rotation = await RefreshAsync(client, session.RefreshToken);
        Assert.Equal(HttpStatusCode.OK, rotation.StatusCode);
        string currentToken = RefreshTokenCookieHelper.ReadSingleRefreshTokenCookie(rotation).Value.ToString();

        // The browser can still hold the rotated token; logout must end the session anyway.
        HttpResponseMessage response = await LogoutAsync(client, session.AccessToken, session.RefreshToken);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        List<RefreshToken> tokens = await GetRefreshTokensAsync(Alice);
        Assert.Equal(2, tokens.Count);
        Assert.All(tokens, t => Assert.NotNull(t.RevokedAt));

        HttpResponseMessage refresh = await RefreshAsync(client, currentToken);
        await AssertUnauthorizedAsync(refresh, AuthenticationErrors.RefreshToken.AlreadyRevoked);
    }

    [Fact]
    public async Task Logout_KeepsOtherSessionsOfTheSameAccountActive()
    {
        HttpClient client = CreateClient();
        await RegisterAccountAsync(client, Alice);
        Session otherDevice = await LoginAsync(client, Alice);
        Session session = await LoginAsync(client, Alice);

        HttpResponseMessage logout = await LogoutAsync(client, session.AccessToken, session.RefreshToken);
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);

        HttpResponseMessage response = await RefreshAsync(client, otherDevice.RefreshToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Logout_WithAccessTokenOfAnotherAccount_RevokesTheSessionOfTheCookie()
    {
        HttpClient client = CreateClient();
        await RegisterAccountAsync(client, Alice);
        await RegisterAccountAsync(client, Bruno);
        Session alice = await LoginAsync(client, Alice);
        Session bruno = await LoginAsync(client, Bruno);

        // Two tabs of one browser: the old tab still holds Alice's access token in memory, but the tabs share
        // the cookie, and Bruno logged in last. The cookie is the session of the browser.
        HttpResponseMessage response = await LogoutAsync(client, alice.AccessToken, bruno.RefreshToken);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        RefreshTokenCookieHelper.AssertRefreshTokenCookieCleared(response);

        RefreshToken brunoToken = Assert.Single(await GetRefreshTokensAsync(Bruno));
        Assert.NotNull(brunoToken.RevokedAt);

        RefreshToken aliceToken = Assert.Single(await GetRefreshTokensAsync(Alice));
        Assert.Null(aliceToken.RevokedAt);
    }

    [Fact]
    public async Task Logout_WithUnknownToken_ReturnsNoContentAndClearsCookie()
    {
        HttpClient client = CreateClient();
        await RegisterAccountAsync(client, Alice);
        Session session = await LoginAsync(client, Alice);

        HttpResponseMessage response = await LogoutAsync(client, session.AccessToken, "not-a-real-token");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        RefreshTokenCookieHelper.AssertRefreshTokenCookieCleared(response);

        RefreshToken stored = Assert.Single(await GetRefreshTokensAsync(Alice));
        Assert.Null(stored.RevokedAt);
    }

    [Theory]
    [InlineData(null)] // no Cookie header at all
    [InlineData("")]   // "refresh-token=": the cookie parser drops a cookie with an empty value
    public async Task Logout_WithoutCookieValue_ReturnsUnauthorizedWithoutSetCookie(string? refreshToken)
    {
        HttpClient client = CreateClient();
        await RegisterAccountAsync(client, Alice);
        Session session = await LoginAsync(client, Alice);

        // The access token does not replace the cookie: the cookie is what identifies the session to end.
        HttpResponseMessage response = await LogoutAsync(client, session.AccessToken, refreshToken);

        await AssertUnauthorizedAsync(response, AuthenticationErrors.RefreshToken.Missing);

        // The request carried no cookie, so there is nothing to clear.
        Assert.False(response.Headers.Contains(HeaderNames.SetCookie));
    }

    [Fact]
    public async Task Logout_WithBlankCookie_ReturnsValidationProblemAndClearsCookie()
    {
        HttpClient client = CreateClient();
        await RegisterAccountAsync(client, Alice);
        Session session = await LoginAsync(client, Alice);

        // "%20" reaches the controller as " ": it passes the null check and fails NotEmpty in the validator.
        HttpResponseMessage response = await LogoutAsync(client, session.AccessToken, "%20");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(ProblemJson, response.Content.Headers.ContentType?.MediaType);

        ValidationProblemDetails? problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal("Validation.Failed", problem.Extensions["code"]?.ToString());
        Assert.Contains(AuthenticationErrors.RefreshToken.Empty.Message, problem.Errors["RefreshToken"]);

        RefreshTokenCookieHelper.AssertRefreshTokenCookieCleared(response);

        // The handler never ran, so the session's token is untouched.
        RefreshToken stored = Assert.Single(await GetRefreshTokensAsync(Alice));
        Assert.Null(stored.RevokedAt);
    }

    [Fact]
    public async Task Logout_WhenSavingFails_ReturnsServerErrorClearsCookieAndKeepsTheFamilyActive()
    {
        HttpClient client = CreateClient();
        await RegisterAccountAsync(client, Alice);
        Session session = await LoginAsync(client, Alice);

        // Only this factory fails to save; registration and login above used the normal one.
        await using WebApplicationFactory<Program> failingFactory = _factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
                services.ConfigureDbContext<AuthenticationContext>(options =>
                    options.AddInterceptors(new FailingSaveChangesInterceptor()))));
        HttpClient failingClient = failingFactory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });

        HttpResponseMessage response = await LogoutAsync(failingClient, session.AccessToken, session.RefreshToken);

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        RefreshTokenCookieHelper.AssertRefreshTokenCookieCleared(response);

        // The family was revoked in memory but never saved, so it is still active (ADR 0012).
        RefreshToken stored = Assert.Single(await GetRefreshTokensAsync(Alice));
        Assert.Null(stored.RevokedAt);

        HttpResponseMessage refresh = await RefreshAsync(client, session.RefreshToken);
        Assert.Equal(HttpStatusCode.OK, refresh.StatusCode);
    }

    [Fact]
    public async Task Logout_WithoutAccessToken_RevokesTokenAndClearsCookie()
    {
        HttpClient client = CreateClient();
        await RegisterAccountAsync(client, Alice);
        Session session = await LoginAsync(client, Alice);

        HttpResponseMessage response = await LogoutAsync(client, accessToken: null, session.RefreshToken);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        RefreshTokenCookieHelper.AssertRefreshTokenCookieCleared(response);

        RefreshToken stored = Assert.Single(await GetRefreshTokensAsync(Alice));
        Assert.NotNull(stored.RevokedAt);
    }

    [Fact]
    public async Task Logout_WithExpiredAccessToken_RevokesTokenAndClearsCookie()
    {
        HttpClient client = CreateClient();
        await RegisterAccountAsync(client, Alice);

        // Log in one hour ago, so the access token is expired for the fake clock and for the real one.
        DateTimeOffset now = _factory.Clock.GetUtcNow();
        _factory.Clock.AdjustTime(now.AddHours(-1));
        Session session = await LoginAsync(client, Alice);
        _factory.Clock.AdjustTime(now);
        Assert.True(new JsonWebToken(session.AccessToken).ValidTo < now.UtcDateTime.AddMinutes(-5));

        // The browser sends both: the front still holds the expired access token (ADR 0012).
        HttpResponseMessage response = await LogoutAsync(client, session.AccessToken, session.RefreshToken);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        RefreshTokenCookieHelper.AssertRefreshTokenCookieCleared(response);

        RefreshToken stored = Assert.Single(await GetRefreshTokensAsync(Alice));
        Assert.NotNull(stored.RevokedAt);
    }

    [Fact]
    public async Task Logout_WhenTheClientDisconnects_StillRevokesTheSession()
    {
        HttpClient client = CreateClient();
        await RegisterAccountAsync(client, Alice);
        Session session = await LoginAsync(client, Alice);

        using var clientAbort = new CancellationTokenSource();
        var interceptor = new ClientAbortInterceptor(clientAbort);
        await using WebApplicationFactory<Program> abortingFactory = _factory.WithDbInterceptor(interceptor);
        HttpClient abortingClient = abortingFactory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            LogoutAsync(abortingClient, session.AccessToken, session.RefreshToken, clientAbort.Token));
        await interceptor.SaveFinished;

        // No response reached the browser, so the database is the only proof that the session ended.
        RefreshToken stored = Assert.Single(await GetRefreshTokensAsync(Alice));
        Assert.NotNull(stored.RevokedAt);
    }

    private sealed record Session(string AccessToken, string RefreshToken);

    private HttpClient CreateClient() =>
        _factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });

    private static string EmailOf(string username) => $"{username}@example.com";

    private static async Task RegisterAccountAsync(HttpClient client, string username)
    {
        var request = new RegisterAccountDto(Username: username, Email: EmailOf(username), Password: Password);

        HttpResponseMessage response = await client.PostAsJsonAsync(RegisterAccountUrl, request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    private static async Task<Session> LoginAsync(HttpClient client, string username)
    {
        var request = new LoginAccountDto(Email: EmailOf(username), Password: Password);

        HttpResponseMessage response = await client.PostAsJsonAsync(LoginUrl, request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        LoginResponseDto? body = await response.Content.ReadFromJsonAsync<LoginResponseDto>();
        Assert.NotNull(body);

        return new Session(body.AccessToken, RefreshTokenCookieHelper.ReadSingleRefreshTokenCookie(response).Value.ToString());
    }

    private static async Task<HttpResponseMessage> RefreshAsync(HttpClient client, string refreshToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, RefreshUrl);
        request.Headers.Add(HeaderNames.Cookie, $"{RefreshCookieName}={refreshToken}");

        return await client.SendAsync(request);
    }

    private static async Task<HttpResponseMessage> LogoutAsync(HttpClient client, string? accessToken, string? refreshToken, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, LogoutUrl);

        if (accessToken is not null)
            request.Headers.Add(HeaderNames.Authorization, $"Bearer {accessToken}");

        if (refreshToken is not null)
            request.Headers.Add(HeaderNames.Cookie, $"{RefreshCookieName}={refreshToken}");

        return await client.SendAsync(request, ct);
    }


    private static async Task AssertUnauthorizedAsync(HttpResponseMessage response, Error expected)
    {
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(ProblemJson, response.Content.Headers.ContentType?.MediaType);

        ProblemDetails? problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal(expected.Code, problem.Extensions["code"]?.ToString());
    }

    private async Task<List<RefreshToken>> GetRefreshTokensAsync(string username)
    {
        await using AuthenticationContext context = postgres.CreateDbContext();

        Email email = Email.Rehydrate(EmailOf(username));
        Account account = await context.Accounts.SingleAsync(a => a.Email == email);
        UserId accountId = UserId.Create(account.Id);

        return await context.RefreshTokens
            .AsNoTracking()
            .Where(r => r.AccountId == accountId)
            .ToListAsync();
    }
}
