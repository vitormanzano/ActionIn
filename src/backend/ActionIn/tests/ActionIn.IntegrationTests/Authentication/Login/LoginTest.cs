using System.Net;
using System.Net.Http.Json;
using ActionIn.Authentication.Application.Dtos;
using ActionIn.Authentication.Domain.Errors;
using ActionIn.Authentication.Domain.ValueObjects;
using ActionIn.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.Net.Http.Headers;

namespace ActionIn.IntegrationTests.Authentication.Login;

[Collection(PostgreSqlCollection.Name)]
public class LoginTest(PostgreSqlFixture postgres) : IAsyncLifetime
{
    private const string RegisterAccountUrl = "/api/v1/auth/register";
    private const string LoginUrl = "/api/v1/auth/login";
    private const string ProblemJson = "application/problem+json";
    private readonly IntegrationTestWebAppFactory _factory = new(postgres.ConnectionString);

    public Task InitializeAsync() => postgres.CleanTableAccountsAsync();

    public async Task DisposeAsync() => await _factory.DisposeAsync();

    private static RegisterAccountDto RegisterAccountRequest()
    {
        return new RegisterAccountDto
            (Username: "vitor", Email: "vitor@example.com", Password: "Secret123");
    }

    private static LoginAccountDto LoginAccountRequest()
    {
        return new LoginAccountDto
            (Email: "vitor@example.com", Password: "Secret123");
    }

    private static async Task RegisterAccountAsync(HttpClient client)
    {
        var registerRequest = RegisterAccountRequest();

        var registerResponse = await client.PostAsJsonAsync(RegisterAccountUrl, registerRequest);

        Assert.Equal(HttpStatusCode.Created, registerResponse.StatusCode);
    }

    [Fact]
    public async Task Login_WithValidAccount_ReturnsAccessToken()
    {
        var client = _factory.CreateClient();

        await RegisterAccountAsync(client);

        var loginRequest = LoginAccountRequest();

        var loginResponse = await client.PostAsJsonAsync(LoginUrl, loginRequest);

        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

        var responseDto = await loginResponse.Content.ReadFromJsonAsync<LoginResponseDto>();
        Assert.NotNull(responseDto);

        Assert.NotEmpty(responseDto.AccessToken);
        Assert.Equal("Bearer", responseDto.TokenType);
        Assert.InRange(responseDto.ExpiresIn, 1, 300);

        var jwt = new JsonWebTokenHandler().ReadJsonWebToken(responseDto.AccessToken);

        await using var context = postgres.CreateDbContext();
        var email = Email.Rehydrate(loginRequest.Email);
        var account = await context.Accounts.SingleAsync(a => a.Email == email);

        Assert.Equal(account.Id.ToString(), jwt.Subject);
    }

    [Theory]
    [InlineData("other@example.com", "Secret123")]
    [InlineData("vitor@example.com", "secret123")]
    public async Task Login_InvalidCredentials_ReturnsUnauthorized(string email, string password)
    {
        var client = _factory.CreateClient();

        await RegisterAccountAsync(client);

        var loginRequest = new LoginAccountDto(email, password);

        var loginResponse = await client.PostAsJsonAsync(LoginUrl, loginRequest);

        Assert.Equal(HttpStatusCode.Unauthorized, loginResponse.StatusCode);
        Assert.False(loginResponse.Headers.Contains(HeaderNames.SetCookie));
        Assert.Equal(ProblemJson, loginResponse.Content.Headers.ContentType?.MediaType);

        var problem = await loginResponse.Content.ReadFromJsonAsync<ProblemDetails>();

        Assert.NotNull(problem);
        Assert.Equal(AuthenticationErrors.Account.InvalidCredentials.Message, problem.Detail);
        Assert.Equal(AuthenticationErrors.Account.InvalidCredentials.Code, problem.Extensions["code"]?.ToString());
    }

    [Fact]
    public async Task Login_WithValidAccount_SetsRefreshTokenCookie()
    {
        var client = _factory.CreateClient();

        await RegisterAccountAsync(client);

        var loginRequest = LoginAccountRequest();

        var loginResponse = await client.PostAsJsonAsync(LoginUrl, loginRequest);

        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
        Assert.True(loginResponse.Headers.TryGetValues(HeaderNames.SetCookie, out var setCookies));

        var cookie = Assert.Single(SetCookieHeaderValue.ParseList(setCookies.ToList()));

        Assert.True(cookie.HttpOnly);
        Assert.True(cookie.Secure);
        Assert.Equal(SameSiteMode.Strict, cookie.SameSite);
        Assert.Equal("/api/v1/auth", cookie.Path.Value);
    }
}
