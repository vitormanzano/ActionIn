using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using ActionIn.Authentication.Application.Dtos;
using ActionIn.Authentication.Data;
using ActionIn.Authentication.Domain.Aggregates;
using ActionIn.Authentication.Domain.Errors;
using ActionIn.Authentication.Domain.ValueObjects;
using ActionIn.Core.DomainObjects;
using ActionIn.IntegrationTests.Infrastructure;
using ActionIn.WebApp.Settings;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using HeaderNames = Microsoft.Net.Http.Headers.HeaderNames;

namespace ActionIn.IntegrationTests.Authentication.EditAccount;

[Collection(PostgreSqlCollection.Name)]
public sealed class EditAccountTest(PostgreSqlFixture postgres) : IAsyncLifetime
{
    private const string RegisterAccountUrl = "/api/v1/auth/register";
    private const string LoginUrl = "/api/v1/auth/login";
    private const string EditAccountUrl = "/api/v1/accounts/me";
    private const string AccountUsername = "vitor";
    private const string AccountEmail = "vitor@example.com";
    private const string AccountPassword = "Secret123";
    private const string NewUsername = "manzano";
    private const string NewPassword = "NewSecret123";
    private readonly IntegrationTestWebAppFactory _factory = new(postgres.ConnectionString);

    public Task InitializeAsync() => postgres.CleanTableAccountsAsync();

    public async Task DisposeAsync() => await _factory.DisposeAsync();

    [Fact]
    public async Task Edit_OnlyUsername_KeepsThePasswordAndTheSessions()
    {
        HttpClient client = await CreateLoggedInClientAsync();

        HttpResponseMessage response = await client.PatchAsJsonAsync(EditAccountUrl, new { username = NewUsername });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        await AssertAccountAsync(NewUsername, AccountPassword, sessionsRevoked: false);
    }

    [Fact]
    public async Task Edit_Password_RevokesEverySessionAndKeepsTheUsername()
    {
        HttpClient client = await CreateLoggedInClientAsync();
        Assert.Equal(HttpStatusCode.OK, (await LoginAsync(client, AccountPassword)).StatusCode); // a second device

        HttpResponseMessage response = await client.PatchAsJsonAsync(EditAccountUrl,
            new { currentPassword = AccountPassword, newPassword = NewPassword });

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(2, (await GetRefreshTokensAsync()).Count);
        await AssertAccountAsync(AccountUsername, NewPassword, sessionsRevoked: true);
        Assert.Equal(HttpStatusCode.Unauthorized, (await LoginAsync(client, AccountPassword)).StatusCode);
    }

    [Fact]
    public async Task Edit_TakenUsernameWithNewPassword_ReturnsConflictAndChangesNothing()
    {
        HttpClient client = await CreateLoggedInClientAsync();
        await RegisterAccountAsync(client, NewUsername, "other@example.com");

        HttpResponseMessage response = await client.PatchAsJsonAsync(EditAccountUrl,
            new { username = NewUsername, currentPassword = AccountPassword, newPassword = NewPassword });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        ProblemDetails? problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal(AuthenticationErrors.Username.AlreadyInUse.Code, problem.Extensions["code"]?.ToString());
        await AssertAccountAsync(AccountUsername, AccountPassword, sessionsRevoked: false);
    }

    [Fact]
    public async Task Edit_WrongCurrentPasswordWithNewUsername_ReturnsBadRequestAndChangesNothing()
    {
        HttpClient client = await CreateLoggedInClientAsync();

        HttpResponseMessage response = await client.PatchAsJsonAsync(EditAccountUrl,
            new { username = NewUsername, currentPassword = "WrongPassword1", newPassword = NewPassword });

        await AssertFieldErrorAsync(response, "CurrentPassword", AuthenticationErrors.Password.CurrentIncorrect.Message);
        await AssertAccountAsync(AccountUsername, AccountPassword, sessionsRevoked: false);
    }

    [Theory]
    [InlineData(null, null, "Account")]
    [InlineData("", null, "Username")]
    [InlineData(null, NewPassword, "CurrentPassword")]
    public async Task Edit_InvalidPayload_ReturnsBadRequestOnTheField(string? username, string? newPassword, string invalidField)
    {
        HttpClient client = await CreateLoggedInClientAsync();

        HttpResponseMessage response = await client.PatchAsJsonAsync(EditAccountUrl, new { username, newPassword });

        await AssertFieldErrorAsync(response, invalidField);
        await AssertAccountAsync(AccountUsername, AccountPassword, sessionsRevoked: false);
    }

    [Fact]
    public async Task Edit_WithoutAccessToken_ReturnsUnauthorized()
    {
        HttpResponseMessage response = await CreateClient().PatchAsJsonAsync(EditAccountUrl, new { username = NewUsername });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Edit_PreflightFromAnAllowedOrigin_AllowsPatch()
    {
        string origin = _factory.Services.GetRequiredService<IOptions<CorsSettings>>().Value.AllowedOrigins[0];
        using var request = new HttpRequestMessage(HttpMethod.Options, EditAccountUrl);
        request.Headers.Add(HeaderNames.Origin, origin);
        request.Headers.Add(HeaderNames.AccessControlRequestMethod, HttpMethod.Patch.Method);

        HttpResponseMessage response = await CreateClient().SendAsync(request);

        Assert.Contains(HttpMethod.Patch.Method, string.Join(',', response.Headers.GetValues(HeaderNames.AccessControlAllowMethods)));
    }

    [Fact]
    public async Task Edit_Password_WhenTheClientDisconnects_StillChangesThePasswordAndRevokesTheSession()
    {
        HttpClient client = await CreateLoggedInClientAsync();

        using var clientAbort = new CancellationTokenSource();
        var interceptor = new ClientAbortInterceptor(clientAbort);
        await using WebApplicationFactory<Program> abortingFactory = _factory.WithDbInterceptor(interceptor);
        HttpClient abortingClient = abortingFactory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
        abortingClient.DefaultRequestHeaders.Authorization = client.DefaultRequestHeaders.Authorization;

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => abortingClient.PatchAsJsonAsync(EditAccountUrl,
            new { currentPassword = AccountPassword, newPassword = NewPassword }, clientAbort.Token));
        await interceptor.SaveFinished;

        // No response reached the browser, so the database is the only proof that the password changed.
        await AssertAccountAsync(AccountUsername, NewPassword, sessionsRevoked: true);
    }

    private HttpClient CreateClient() =>
        _factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });

    private async Task<HttpClient> CreateLoggedInClientAsync()
    {
        HttpClient client = CreateClient();
        await RegisterAccountAsync(client, AccountUsername, AccountEmail);

        HttpResponseMessage response = await LoginAsync(client, AccountPassword);
        LoginResponseDto? login = await response.Content.ReadFromJsonAsync<LoginResponseDto>();
        Assert.NotNull(login);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.AccessToken);
        return client;
    }

    private static async Task RegisterAccountAsync(HttpClient client, string username, string email)
    {
        HttpResponseMessage response = await client.PostAsJsonAsync(RegisterAccountUrl, new RegisterAccountDto(username, email, AccountPassword));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    private static Task<HttpResponseMessage> LoginAsync(HttpClient client, string password) =>
        client.PostAsJsonAsync(LoginUrl, new LoginAccountDto(AccountEmail, password));

    private static async Task AssertFieldErrorAsync(HttpResponseMessage response, string field, string? message = null)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        ValidationProblemDetails? problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal(field, Assert.Single(problem.Errors.Keys));

        if (message is not null)
            Assert.Equal(message, Assert.Single(problem.Errors[field]));
    }

    /// <summary>
    /// Reads the database: a status code alone would pass even if the change was never saved. The login goes
    /// last because it issues a new refresh token.
    /// </summary>
    private async Task AssertAccountAsync(string username, string password, bool sessionsRevoked)
    {
        Assert.Equal(username, (await GetAccountAsync()).Username.Text);

        List<RefreshToken> tokens = await GetRefreshTokensAsync();
        Assert.NotEmpty(tokens);
        Assert.All(tokens, t => Assert.Equal(sessionsRevoked, t.IsRevoked));

        Assert.Equal(HttpStatusCode.OK, (await LoginAsync(CreateClient(), password)).StatusCode);
    }

    private async Task<Account> GetAccountAsync()
    {
        await using AuthenticationContext context = postgres.CreateDbContext();
        Email email = Email.Rehydrate(AccountEmail);

        return await context.Accounts.AsNoTracking().SingleAsync(a => a.Email == email);
    }

    private async Task<List<RefreshToken>> GetRefreshTokensAsync()
    {
        UserId accountId = UserId.Create((await GetAccountAsync()).Id);

        await using AuthenticationContext context = postgres.CreateDbContext();

        return await context.RefreshTokens
            .AsNoTracking()
            .Where(r => r.AccountId == accountId)
            .ToListAsync();
    }
}
