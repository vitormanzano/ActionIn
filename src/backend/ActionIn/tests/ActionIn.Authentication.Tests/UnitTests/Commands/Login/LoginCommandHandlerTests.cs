using ActionIn.Authentication.AntiCorruption.Jwt;
using ActionIn.Authentication.Application.Commands.Login;
using ActionIn.Authentication.Application.Token;
using ActionIn.Authentication.Domain.Aggregates;
using ActionIn.Authentication.Domain.Errors;
using ActionIn.Authentication.Tests.UnitTests.Infrastructure;
using ActionIn.Core.Results;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

namespace ActionIn.Authentication.Tests.UnitTests.Commands.Login;

public sealed class LoginCommandHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 7, 14, 0, 0, TimeSpan.Zero);
    private const int LifetimeInDays = 3;
    private const string Email = "vitor@example.com";
    private const string Password = "Secret123";

    private readonly FakeTimeProvider _time = new(Now);
    private readonly FakePasswordHasher _hasher = new();
    private readonly AuthenticationRepositoryInMemory _accounts = new();

    private readonly JwtSettings _jwtSettings = new()
    {
        Key = "unit-tests-signing-key-0123456789abcdef",
        Issuer = "ActionIn",
        Audience = "ActionIn",
        ExpirationTimeInMinutes = 5
    };

    private readonly RefreshTokenSettings _refreshSettings = new() { LifetimeInDays = LifetimeInDays };

    private LoginCommandHandler CreateHandler(RefreshTokenRepositoryInMemory refreshTokens) =>
        new(_accounts,
            _time,
            Options.Create(_refreshSettings),
            refreshTokens,
            new JwtTokenProvider(Options.Create(_jwtSettings), _time),
            _hasher);

    private void RegisterAccount()
    {
        Result<Account> result = Account.Register("vitor", Email, Password, _hasher);

        Assert.True(result.IsSuccess, "Test setup: the account data must be valid");
        _accounts.Register(result.Value);
    }

    [Fact]
    public async Task Handle_ValidCredentials_IssuesRefreshTokenThatExpiresAfterTheConfiguredLifetime()
    {
        RegisterAccount();
        var refreshTokens = new RefreshTokenRepositoryInMemory();

        var result = await CreateHandler(refreshTokens)
            .Handle(new LoginCommand(Email, Password), CancellationToken.None);

        Assert.True(result.IsSuccess);
        var stored = Assert.Single(refreshTokens.RefreshTokens);
        Assert.Equal(Now.AddDays(LifetimeInDays), stored.ExpiresAt);
        Assert.Equal(stored.ExpiresAt, result.Value.RefreshTokenExpiresAt);
    }

    [Fact]
    public async Task Handle_ValidCredentials_StoresTheHashOfTheReturnedToken()
    {
        RegisterAccount();
        var refreshTokens = new RefreshTokenRepositoryInMemory();
        var provider = new JwtTokenProvider(Options.Create(_jwtSettings), _time);

        var result = await CreateHandler(refreshTokens)
            .Handle(new LoginCommand(Email, Password), CancellationToken.None);

        var stored = Assert.Single(refreshTokens.RefreshTokens);
        Assert.Equal(provider.HashRefreshToken(result.Value.RefreshToken), stored.Hash);
    }

    [Theory]
    [InlineData(Email, "WrongPassword1")]
    [InlineData("unknown@example.com", Password)]
    public async Task Handle_InvalidCredentials_ReturnsInvalidCredentialsAndIssuesNoToken(string email, string password)
    {
        RegisterAccount();
        var refreshTokens = new RefreshTokenRepositoryInMemory();

        var result = await CreateHandler(refreshTokens)
            .Handle(new LoginCommand(email, password), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(AuthenticationErrors.Account.InvalidCredentials.Code, result.Error.Code);
        Assert.Empty(refreshTokens.RefreshTokens);
    }

    [Fact]
    public async Task Handle_CommitFails_ReturnsTheCommitError()
    {
        RegisterAccount();
        var commitError = Error.Failure("Database.CommitFailed", "The database is unavailable.");
        var refreshTokens = new RefreshTokenRepositoryInMemory(new FakeUnitOfWork(Result.Failure(commitError)));

        var result = await CreateHandler(refreshTokens)
            .Handle(new LoginCommand(Email, Password), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(commitError.Code, result.Error.Code);
    }
}


