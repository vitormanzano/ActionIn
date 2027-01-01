using ActionIn.Authentication.Application.Commands.EditAccount;
using ActionIn.Authentication.Domain.Aggregates;
using ActionIn.Authentication.Domain.Errors;
using ActionIn.Authentication.Domain.Services;
using ActionIn.Authentication.Tests.UnitTests.Infrastructure;
using ActionIn.Core.DomainObjects;
using ActionIn.Core.Results;
using Microsoft.Extensions.Time.Testing;

namespace ActionIn.Authentication.Tests.UnitTests.Commands.EditAccount;

public sealed class EditAccountCommandHandlerTests
{
    private const string Username = "vitor";
    private const string Password = "Secret123";
    private const string NewUsername = "manzano";
    private const string NewPassword = "NewSecret123";
    private const string WrongPassword = "WrongPassword1";

    private static readonly DateTimeOffset Now = new(2026, 12, 7, 14, 0, 0, TimeSpan.Zero);

    private readonly FakePasswordHasher _hasher = new();
    private readonly RefreshTokenRepositoryInMemory _refreshTokens = new();

    private EditAccountCommandHandler CreateHandler(AuthenticationRepositoryInMemory accounts) =>
        new(accounts, _hasher, new FakeTimeProvider(Now), new RefreshTokenRevocationService(_refreshTokens));

    private Task<Result> Handle(FakeUnitOfWork unitOfWork, Account account, string? currentPassword, string? username, string? newPassword)
    {
        var accountId = UserId.Create(account.Id);
        var accounts = new AuthenticationRepositoryInMemory(unitOfWork);
        accounts.Register(account);
        _refreshTokens.Register(RefreshToken.Issue(new string('a', RefreshToken.HashLength), accountId, Now, TimeSpan.FromDays(7)));

        return CreateHandler(accounts)
            .Handle(new EditAccountCommand(accountId, currentPassword, username, newPassword), CancellationToken.None);
    }

    private Account CreateAccount()
    {
        Result<Account> result = Account.Register(Username, "vitor@example.com", Password, _hasher);

        Assert.True(result.IsSuccess, "Test setup: the account data must be valid");
        return result.Value;
    }

    [Theory]
    [InlineData(null, NewUsername, null, NewUsername, Password)]
    [InlineData(Password, null, NewPassword, Username, NewPassword)]
    [InlineData(Password, NewUsername, NewPassword, NewUsername, NewPassword)]
    public async Task Handle_ValidData_ChangesOnlyTheSentFields(
        string? currentPassword, string? username, string? newPassword, string expectedUsername, string expectedPassword)
    {
        var account = CreateAccount();
        var unitOfWork = new FakeUnitOfWork();

        var result = await Handle(unitOfWork, account, currentPassword, username, newPassword);

        Assert.True(result.IsSuccess);
        Assert.Equal(expectedUsername, account.Username.Text);
        Assert.True(account.VerifyPassword(expectedPassword, _hasher).IsSuccess);
        Assert.Equal(1, unitOfWork.CommitCalls);
    }

    [Theory]
    [InlineData(null, "", null, nameof(EditAccountCommand.Username))]
    [InlineData(Password, null, "", nameof(EditAccountCommand.NewPassword))]
    [InlineData(WrongPassword, null, NewPassword, nameof(EditAccountCommand.CurrentPassword))]
    [InlineData(WrongPassword, NewUsername, NewPassword, nameof(EditAccountCommand.CurrentPassword))]
    public async Task Handle_InvalidData_ReturnsTheFieldErrorAndDoesNotCommit(
        string? currentPassword, string? username, string? newPassword, string expectedField)
    {
        var unitOfWork = new FakeUnitOfWork();

        var result = await Handle(unitOfWork, CreateAccount(), currentPassword, username, newPassword);

        Assert.True(result.IsFailure);
        var fieldError = Assert.Single(result.Error.FieldErrors);
        Assert.Equal(expectedField, fieldError.Field);
        Assert.Equal(0, unitOfWork.CommitCalls);
        Assert.Null(Assert.Single(_refreshTokens.RefreshTokens).RevokedAt);
    }

    [Fact]
    public async Task Handle_PasswordChanged_RevokesTheRefreshTokens()
    {
        var result = await Handle(new FakeUnitOfWork(), CreateAccount(), Password, null, NewPassword);

        Assert.True(result.IsSuccess);
        Assert.Equal(Now, Assert.Single(_refreshTokens.RefreshTokens).RevokedAt);
    }

    [Fact]
    public async Task Handle_OnlyUsernameChanged_KeepsTheRefreshTokens()
    {
        var result = await Handle(new FakeUnitOfWork(), CreateAccount(), null, NewUsername, null);

        Assert.True(result.IsSuccess);
        Assert.Null(Assert.Single(_refreshTokens.RefreshTokens).RevokedAt);
    }

    [Fact]
    public async Task Handle_InvalidUsernameAndWrongPassword_ReturnsBothFieldErrors()
    {
        var result = await Handle(new FakeUnitOfWork(), CreateAccount(), WrongPassword, "", NewPassword);

        Assert.True(result.IsFailure);
        Assert.Equal(
            [AuthenticationErrors.Username.Empty.Code, AuthenticationErrors.Password.CurrentIncorrect.Code],
            result.Error.FieldErrors.Select(e => e.Code));
    }

    [Fact]
    public async Task Handle_UnknownAccount_ReturnsNotFound()
    {
        var result = await CreateHandler(new AuthenticationRepositoryInMemory()).Handle(
            new EditAccountCommand(UserId.Create(Guid.NewGuid()), null, NewUsername, null), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(AuthenticationErrors.Account.NotFound.Code, result.Error.Code);
    }

    [Fact]
    public async Task Handle_CommitFails_ReturnsTheCommitError()
    {
        var unitOfWork = new FakeUnitOfWork(Result.Failure(AuthenticationErrors.Username.AlreadyInUse));

        var result = await Handle(unitOfWork, CreateAccount(), null, NewUsername, null);

        Assert.True(result.IsFailure);
        Assert.Equal(AuthenticationErrors.Username.AlreadyInUse.Code, result.Error.Code);
    }
}
