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
using Microsoft.EntityFrameworkCore;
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
    private const string RefreshCookiePath = "/api/v1/auth";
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
        AssertRefreshTokenCookieCleared(response);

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
        string currentToken = ReadRefreshTokenCookie(rotation).Value.ToString();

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
    public async Task Logout_WithRefreshTokenOfAnotherAccount_ClearsCookieWithoutRevokingIt()
    {
        HttpClient client = CreateClient();
        await RegisterAccountAsync(client, Alice);
        await RegisterAccountAsync(client, Bruno);
        Session alice = await LoginAsync(client, Alice);
        Session bruno = await LoginAsync(client, Bruno);

        HttpResponseMessage response = await LogoutAsync(client, alice.AccessToken, bruno.RefreshToken);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        AssertRefreshTokenCookieCleared(response);

        RefreshToken brunoToken = Assert.Single(await GetRefreshTokensAsync(Bruno));
        Assert.Null(brunoToken.RevokedAt);

        HttpResponseMessage refresh = await RefreshAsync(client, bruno.RefreshToken);
        Assert.Equal(HttpStatusCode.OK, refresh.StatusCode);
    }

    [Fact]
    public async Task Logout_WithUnknownToken_ReturnsNoContentAndClearsCookie()
    {
        HttpClient client = CreateClient();
        await RegisterAccountAsync(client, Alice);
        Session session = await LoginAsync(client, Alice);

        HttpResponseMessage response = await LogoutAsync(client, session.AccessToken, "not-a-real-token");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        AssertRefreshTokenCookieCleared(response);

        RefreshToken stored = Assert.Single(await GetRefreshTokensAsync(Alice));
        Assert.Null(stored.RevokedAt);
    }

    [Fact]
    public async Task Logout_WithoutCookie_ReturnsNoContent()
    {
        HttpClient client = CreateClient();
        await RegisterAccountAsync(client, Alice);
        Session session = await LoginAsync(client, Alice);

        HttpResponseMessage response = await LogoutAsync(client, session.AccessToken, refreshToken: null);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.False(response.Headers.Contains(HeaderNames.SetCookie));
    }

    [Fact]
    public async Task Logout_WithoutAccessToken_ReturnsUnauthorizedAndKeepsTheSession()
    {
        HttpClient client = CreateClient();
        await RegisterAccountAsync(client, Alice);
        Session session = await LoginAsync(client, Alice);

        HttpResponseMessage response = await LogoutAsync(client, accessToken: null, session.RefreshToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.False(response.Headers.Contains(HeaderNames.SetCookie));

        RefreshToken stored = Assert.Single(await GetRefreshTokensAsync(Alice));
        Assert.Null(stored.RevokedAt);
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

        return new Session(body.AccessToken, ReadRefreshTokenCookie(response).Value.ToString());
    }

    private static async Task<HttpResponseMessage> RefreshAsync(HttpClient client, string refreshToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, RefreshUrl);
        request.Headers.Add(HeaderNames.Cookie, $"{RefreshCookieName}={refreshToken}");

        return await client.SendAsync(request);
    }

    private static async Task<HttpResponseMessage> LogoutAsync(HttpClient client, string? accessToken, string? refreshToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, LogoutUrl);

        if (accessToken is not null)
            request.Headers.Add(HeaderNames.Authorization, $"Bearer {accessToken}");

        if (refreshToken is not null)
            request.Headers.Add(HeaderNames.Cookie, $"{RefreshCookieName}={refreshToken}");

        return await client.SendAsync(request);
    }

    private static SetCookieHeaderValue ReadRefreshTokenCookie(HttpResponseMessage response)
    {
        Assert.True(response.Headers.TryGetValues(HeaderNames.SetCookie, out var setCookies));
        return Assert.Single(SetCookieHeaderValue.ParseList(setCookies.ToList()));
    }

    private static void AssertRefreshTokenCookieCleared(HttpResponseMessage response)
    {
        SetCookieHeaderValue cookie = ReadRefreshTokenCookie(response);

        Assert.Equal(RefreshCookieName, cookie.Name.ToString());
        Assert.Empty(cookie.Value.ToString());

        // The browser replaces a cookie only when name, domain and path match the ones it was set with.
        Assert.Equal(RefreshCookiePath, cookie.Path.Value);
        Assert.NotNull(cookie.Expires);
        Assert.True(cookie.Expires < DateTimeOffset.UtcNow, "The cookie must expire in the past for the browser to drop it.");

        Assert.True(cookie.HttpOnly);
        Assert.True(cookie.Secure);
        Assert.Equal(SameSiteMode.Strict, cookie.SameSite);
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
