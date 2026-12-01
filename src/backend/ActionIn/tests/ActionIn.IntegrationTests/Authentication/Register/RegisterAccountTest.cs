using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Net;
using System.Net.Http.Json;
using ActionIn.Authentication.Application.Dtos;
using ActionIn.IntegrationTests.Infrastructure;
using ActionIn.Authentication.Domain.ValueObjects;

namespace ActionIn.IntegrationTests.Authentication.Register;

[Collection(PostgreSqlCollection.Name)]
public class RegisterAccountTest(PostgreSqlFixture postgres) : IAsyncLifetime
{
    private const string RegisterAccountUrl = "/Authentication/Register";
    private const string ProblemJson = "application/problem+json";
    private readonly IntegrationTestWebAppFactory _factory = new(postgres.ConnectionString);

    public Task InitializeAsync() => postgres.CleanTableAccountsAsync();

    public async Task DisposeAsync() => await _factory.DisposeAsync();

    private static RegisterAccountDto CreateRequest()
    {
        return new RegisterAccountDto
            (Username: "vitor", Email: "vitor@example.com", Password: "Secret123");
    }

    [Fact]
    public async Task Register_ShouldInsertANewAccount_AndSendAnEmail()
    {
        var request = CreateRequest();
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync(RegisterAccountUrl, request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var email = Assert.Single(_factory.EmailSender.SentMessages);

        Assert.Equal(request.Email, email.To);

        await using var context = postgres.CreateDbContext();
        var rehydratedEmail = Email.Rehydrate(request.Email);

        var exists = await context.Accounts.AnyAsync(a => a.Email == rehydratedEmail);
        Assert.True(exists);
    }

    [Fact]
    public async Task Register_DuplicatedEmail_ReturnsFailureWithConflictStatusCode()
    {
        var request = CreateRequest();
        var client = _factory.CreateClient();

        var firstResponse = await client.PostAsJsonAsync(RegisterAccountUrl, request);
        Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);

        var secondResponse = await client.PostAsJsonAsync(RegisterAccountUrl, request with { Username = "otheruser" });

        Assert.Equal(HttpStatusCode.Conflict, secondResponse.StatusCode);
        Assert.Equal(ProblemJson, secondResponse.Content.Headers.ContentType?.MediaType);

        var problem = await secondResponse.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal("Email.AlreadyInUse", problem.Extensions["code"]?.ToString());

        await using var context = postgres.CreateDbContext();

        var email = Email.Rehydrate(request.Email);
        var accounts = await context.Accounts.CountAsync(a => a.Email == email);
        Assert.Equal(1, accounts);

        Assert.Single(_factory.EmailSender.SentMessages);
    }

    [Theory]
    [InlineData("v", "vi@gmail.com", "example123", "Username")]
    [InlineData("vitor", "invalid", "example123", "Email")]
    [InlineData("vitor", "vi@gmail.com", "abc", "Password")]
    public async Task Register_InvalidPayload_ReturnsFailureWithBadRequestStatusCode(
          string username, string email, string password, string invalidField)
    {
        var request = new RegisterAccountDto(username, email, password);
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync(RegisterAccountUrl, request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(ProblemJson, response.Content.Headers.ContentType?.MediaType);

        var problem = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal("Account.InvalidData", problem.Extensions["code"]?.ToString());
        Assert.Contains(invalidField, problem.Errors.Keys);

        await using var context = postgres.CreateDbContext();

        var rehydratedEmail = Email.Rehydrate(request.Email);
        var accounts = await context.Accounts.CountAsync(a => a.Email == rehydratedEmail);
        Assert.Equal(0, accounts);

        Assert.Empty(_factory.EmailSender.SentMessages);
    }

    [Theory]
    [InlineData("", "vitor@example.com", "example123", "Username")]
    [InlineData("vitor", "", "example123", "Email")]
    [InlineData("vitor", "vitor@example.com", "", "Password")]
    [InlineData("", "", "", "Username")]
    public async Task Register_EmptyFields_ReturnsCommandValidationFailed(string username, string email, string password, string invalidField)
    {
        var request = new RegisterAccountDto(username, email, password);
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync(RegisterAccountUrl, request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(ProblemJson, response.Content.Headers.ContentType?.MediaType);

        var problem = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal("Validation.Failed", problem.Extensions["code"]?.ToString());
        Assert.Contains(invalidField, problem.Errors.Keys);

        await using var context = postgres.CreateDbContext();

        var rehydratedEmail = Email.Rehydrate(request.Email);
        var accounts = await context.Accounts.CountAsync(a => a.Email == rehydratedEmail);
        Assert.Equal(0, accounts);

        Assert.Empty(_factory.EmailSender.SentMessages);
    }

    [Fact]
    public async Task Register_TooLongUsername_ReturnsCommandValidationFailed()
    {
        var username = new string('a', Username.MaxLength + 1);
        var email = "vi@example.com";
        var password = "secret123";
        var invalidField = "Username";

        var request = new RegisterAccountDto(username, email, password);
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync(RegisterAccountUrl, request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(ProblemJson, response.Content.Headers.ContentType?.MediaType);

        var problem = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal("Validation.Failed", problem.Extensions["code"]?.ToString());
        Assert.Contains(invalidField, problem.Errors.Keys);

        await using var context = postgres.CreateDbContext();

        var rehydratedEmail = Email.Rehydrate(request.Email);
        var accounts = await context.Accounts.CountAsync(a => a.Email == rehydratedEmail);
        Assert.Equal(0, accounts);

        Assert.Empty(_factory.EmailSender.SentMessages);
    }

    [Fact]
    public async Task Register_TooLongEmail_ReturnsCommandValidationFailed()
    {
        var username = "vitor";

        const string domain = "@example.com";
        string email = new string('a', Email.MaxLength + 1 - domain.Length) + domain;

        var password = "secret123";
        var invalidField = "Email";

        var request = new RegisterAccountDto(username, email, password);
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync(RegisterAccountUrl, request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(ProblemJson, response.Content.Headers.ContentType?.MediaType);

        var problem = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal("Validation.Failed", problem.Extensions["code"]?.ToString());
        Assert.Contains(invalidField, problem.Errors.Keys);

        await using var context = postgres.CreateDbContext();

        var rehydratedEmail = Email.Rehydrate(request.Email);
        var accounts = await context.Accounts.CountAsync(a => a.Email == rehydratedEmail);
        Assert.Equal(0, accounts);

        Assert.Empty(_factory.EmailSender.SentMessages);
    }

    [Fact]
    public async Task Register_TooLongPassword_ReturnsCommandValidationFailed()
    {
        var username = "vitor";
        var email = "vi@example.com";
        var password = new string('a', Password.MaxLength + 1);
        var invalidField = "Password";

        var request = new RegisterAccountDto(username, email, password);
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync(RegisterAccountUrl, request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(ProblemJson, response.Content.Headers.ContentType?.MediaType);

        var problem = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal("Validation.Failed", problem.Extensions["code"]?.ToString());
        Assert.Contains(invalidField, problem.Errors.Keys);

        await using var context = postgres.CreateDbContext();

        var rehydratedEmail = Email.Rehydrate(request.Email);
        var accounts = await context.Accounts.CountAsync(a => a.Email == rehydratedEmail);
        Assert.Equal(0, accounts);

        Assert.Empty(_factory.EmailSender.SentMessages);
    }
}


