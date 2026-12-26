using System.Net;
using System.Net.Http.Json;
using ActionIn.Authentication.Application.Dtos;
using ActionIn.Authentication.Application.Token;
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
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.Net.Http.Headers;

namespace ActionIn.IntegrationTests.Authentication.Refresh;

[Collection(PostgreSqlCollection.Name)]
public sealed class RefreshTest(PostgreSqlFixture postgres) : IAsyncLifetime
{
    private const string RegisterAccountUrl = "/api/v1/auth/register";
    private const string LoginUrl = "/api/v1/auth/login";
    private const string RefreshUrl = "/api/v1/auth/refresh";
    private const string ProblemJson = "application/problem+json";
    private const string RefreshCookieName = "refresh-token";
    private readonly IntegrationTestWebAppFactory _factory = new(postgres.ConnectionString);

    public Task InitializeAsync() => postgres.CleanTableAccountsAsync();

    public async Task DisposeAsync() => await _factory.DisposeAsync();


    [Fact]
    public async Task Refresh_WithValidRefreshToken_ReturnsNewAccessTokenAndRotatesCookie()
    {
        var client = CreateClient();
        await RegisterAccountAsync(client);
        string loginToken = await LoginAsync(client);

        HttpResponseMessage response = await RefreshAsync(client, loginToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        RefreshResponseDto? body = await response.Content.ReadFromJsonAsync<RefreshResponseDto>();
        Assert.NotNull(body);
        Assert.Equal("Bearer", body.TokenType);
        Assert.InRange(body.ExpiresIn, 1, 300);

        JsonWebToken jwt = new JsonWebTokenHandler().ReadJsonWebToken(body.AccessToken);
        Assert.Equal((await GetAccountIdAsync()).ToString(), jwt.Subject);

        SetCookieHeaderValue cookie = RefreshTokenCookieHelper.ReadSingleRefreshTokenCookie(response);
        Assert.NotEqual(loginToken, cookie.Value.ToString());
        Assert.True(cookie.HttpOnly);
        Assert.True(cookie.Secure);
        Assert.Equal(SameSiteMode.Strict, cookie.SameSite);
        Assert.Equal("/api/v1/auth", cookie.Path.Value);
    }

    [Fact]
    public async Task Refresh_WithRotatedToken_ReturnsUnauthorizedAndRevokesFamily()
    {
        HttpClient client = CreateClient();
        await RegisterAccountAsync(client);
        string tokenA = await LoginAsync(client);

        HttpResponseMessage rotation = await RefreshAsync(client, tokenA);
        Assert.Equal(HttpStatusCode.OK, rotation.StatusCode);
        string tokenB = RefreshTokenCookieHelper.ReadSingleRefreshTokenCookie(rotation).Value.ToString();

        HttpResponseMessage reuse = await RefreshAsync(client, tokenA);
        RefreshTokenCookieHelper.AssertRefreshTokenCookieCleared(reuse);

        await AssertUnauthorizedAsync(reuse, AuthenticationErrors.RefreshToken.AlreadyRevoked);

        // The database is the proof: a 401 alone would pass even if the revocation was never saved.
        List<RefreshToken> tokens = await GetRefreshTokensAsync();
        Assert.Equal(2, tokens.Count);
        Assert.All(tokens, t => Assert.NotNull(t.RevokedAt));

        // B was never reused, but it belongs to the compromised family.
        HttpResponseMessage withB = await RefreshAsync(client, tokenB);
        Assert.Equal(HttpStatusCode.Unauthorized, withB.StatusCode);
        RefreshTokenCookieHelper.AssertRefreshTokenCookieCleared(withB);
    }

    [Fact]
    public async Task Refresh_WithRotatedToken_KeepsOtherSessionsActive()
    {
        HttpClient client = CreateClient();
        await RegisterAccountAsync(client);
        string otherDevice = await LoginAsync(client);
        string tokenA = await LoginAsync(client);

        Assert.Equal(HttpStatusCode.OK, (await RefreshAsync(client, tokenA)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await RefreshAsync(client, tokenA)).StatusCode);

        HttpResponseMessage response = await RefreshAsync(client, otherDevice);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Refresh_WithExpiredToken_ReturnsUnauthorizedWithoutRevokingIt()
    {
        HttpClient client = CreateClient();
        await RegisterAccountAsync(client);
        string token = await LoginAsync(client);

        TimeSpan lifetime = _factory.Services.GetRequiredService<IOptions<RefreshTokenSettings>>().Value.Lifetime;
        _factory.Clock.Advance(lifetime); // expired when now >= ExpiresAt

        HttpResponseMessage response = await RefreshAsync(client, token);

        await AssertUnauthorizedAsync(response, AuthenticationErrors.RefreshToken.Expired);

        RefreshToken stored = Assert.Single(await GetRefreshTokensAsync());
        Assert.Null(stored.RevokedAt);

        RefreshTokenCookieHelper.AssertRefreshTokenCookieCleared(response);
    }

    [Fact]
    public async Task Refresh_WithUnknownToken_ReturnsUnauthorized()
    {
        HttpResponseMessage response = await RefreshAsync(CreateClient(), "not-a-real-token");

        await AssertUnauthorizedAsync(response, AuthenticationErrors.RefreshToken.NotFound);
        RefreshTokenCookieHelper.AssertRefreshTokenCookieCleared(response);
    }

    [Theory]
    [InlineData(null)] // no Cookie header at all
    [InlineData("")]   // "refresh-token=": the cookie parser drops a cookie with an empty value
    public async Task Refresh_WithoutCookieValue_ReturnsUnauthorizedWithoutSetCookie(string? refreshToken)
    {
        HttpResponseMessage response = await RefreshAsync(CreateClient(), refreshToken);

        await AssertUnauthorizedAsync(response, AuthenticationErrors.RefreshToken.Missing);

        // The request carried no cookie, so there is nothing to clear.
        Assert.False(response.Headers.Contains(HeaderNames.SetCookie));
    }

    [Fact]
    public async Task Refresh_WithBlankCookie_ReturnsValidationProblemAndClearsCookie()
    {
        // "%20" reaches the controller as " ": it passes the null check and fails NotEmpty in the validator.
        HttpResponseMessage response = await RefreshAsync(CreateClient(), "%20");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(ProblemJson, response.Content.Headers.ContentType?.MediaType);

        ValidationProblemDetails? problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal("Validation.Failed", problem.Extensions["code"]?.ToString());
        Assert.Contains(AuthenticationErrors.RefreshToken.Empty.Message, problem.Errors["RefreshToken"]);

        RefreshTokenCookieHelper.AssertRefreshTokenCookieCleared(response);
    }

    [Fact]
    public async Task Refresh_WhenSavingFails_ReturnsServerErrorKeepsTheCookie()
    {
        HttpClient client = CreateClient();
        await RegisterAccountAsync(client);
        string token = await LoginAsync(client);

        // Only this factory fails to save; registration and login above used the normal one.
        await using WebApplicationFactory<Program> failingFactory = _factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
                services.ConfigureDbContext<AuthenticationContext>(options =>
                    options.AddInterceptors(new FailingSaveChangesInterceptor()))));
        HttpClient failingClient = failingFactory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });

        HttpResponseMessage response = await RefreshAsync(failingClient, token);

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);

        // That response should not have a RT cookie
        // Keeps the previous cookie
        Assert.False(response.Headers.Contains(HeaderNames.SetCookie));

        RefreshToken stored = Assert.Single(await GetRefreshTokensAsync());
        Assert.Null(stored.RevokedAt);

        response = await RefreshAsync(client, token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Refresh_WithRotatedToken_WhenTheClientDisconnects_StillRevokesTheFamily()
    {
        HttpClient client = CreateClient();
        await RegisterAccountAsync(client);
        string token = await LoginAsync(client);
        Assert.Equal(HttpStatusCode.OK, (await RefreshAsync(client, token)).StatusCode);

        using var clientAbort = new CancellationTokenSource();
        var interceptor = new ClientAbortInterceptor(clientAbort);
        await using WebApplicationFactory<Program> abortingFactory = _factory.WithDbInterceptor(interceptor);
        HttpClient abortingClient = abortingFactory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => RefreshAsync(abortingClient, token, clientAbort.Token));
        await interceptor.SaveFinished;

        List<RefreshToken> tokens = await GetRefreshTokensAsync();
        Assert.Equal(2, tokens.Count);
        Assert.All(tokens, t => Assert.NotNull(t.RevokedAt));
    }

    [Fact]
    public async Task Refresh_WhenTheClientDisconnects_KeepsThePresentedTokenValid()
    {
        HttpClient client = CreateClient();
        await RegisterAccountAsync(client);
        string token = await LoginAsync(client);

        using var clientAbort = new CancellationTokenSource();
        var interceptor = new ClientAbortInterceptor(clientAbort);
        await using WebApplicationFactory<Program> abortingFactory = _factory.WithDbInterceptor(interceptor);
        HttpClient abortingClient = abortingFactory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => RefreshAsync(abortingClient, token, clientAbort.Token));
        await interceptor.SaveFinished;

        // The browser never got the new cookie. Had the rotation been saved, the next refresh would present a
        // rotated token and be treated as reuse, so a successful rotation must respect the cancellation.
        RefreshToken stored = Assert.Single(await GetRefreshTokensAsync());
        Assert.Null(stored.RevokedAt);

        Assert.Equal(HttpStatusCode.OK, (await RefreshAsync(client, token)).StatusCode);
    }

    private HttpClient CreateClient() =>
        _factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });

    private static RegisterAccountDto RegisterAccountRequest() =>
         new(Username: "vitor", Email: "vitor@example.com", Password: "Secret123");

    private static LoginAccountDto LoginAccountRequest() =>
         new(Email: "vitor@example.com", Password: "Secret123");

    private static async Task RegisterAccountAsync(HttpClient client)
    {
        HttpResponseMessage response = await client.PostAsJsonAsync(RegisterAccountUrl, RegisterAccountRequest());
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    private static async Task<string> LoginAsync(HttpClient client)
    {

        HttpResponseMessage response = await client.PostAsJsonAsync(LoginUrl, LoginAccountRequest());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return RefreshTokenCookieHelper.ReadSingleRefreshTokenCookie(response).Value.ToString();

    }

    private static async Task<HttpResponseMessage> RefreshAsync(HttpClient client, string? refreshToken, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, RefreshUrl);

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

    private async Task<Guid> GetAccountIdAsync()
    {
        await using AuthenticationContext context = postgres.CreateDbContext();
        Email email = Email.Rehydrate(RegisterAccountRequest().Email);

        Account account = await context.Accounts.SingleAsync(a => a.Email == email);
        return account.Id;
    }

    private async Task<List<RefreshToken>> GetRefreshTokensAsync()
    {
        UserId accountId = UserId.Create(await GetAccountIdAsync());

        await using AuthenticationContext context = postgres.CreateDbContext();

        return await context.RefreshTokens
            .AsNoTracking()
            .Where(r => r.AccountId == accountId)
            .ToListAsync();
    }
}


