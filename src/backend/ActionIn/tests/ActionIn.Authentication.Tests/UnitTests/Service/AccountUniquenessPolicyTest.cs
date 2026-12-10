using ActionIn.Authentication.Domain.Aggregates;
using ActionIn.Authentication.Domain.Errors;
using ActionIn.Authentication.Domain.Services;
using ActionIn.Authentication.Tests.UnitTests.Infrastructure;
using ActionIn.Core.Results;

namespace ActionIn.Authentication.Tests.UnitTests.Service;

public sealed class AccountUniquenessPolicyTest
{
    private const string RegisteredEmail = "vitor@example.com";
    private const string RegisteredUsername = "vitor";

    private readonly AuthenticationRepositoryInMemory _repository = new();
    private readonly FakePasswordHasher _hasher = new();

    private readonly AccountUniquenessPolicy _policy;

    public AccountUniquenessPolicyTest()
    {
        _policy = new AccountUniquenessPolicy(_repository);
    }

    private Account CreateAccount(string username, string email)
    {
        Result<Account> result = Account.Register(username, email, "Secret123", _hasher);

        Assert.True(result.IsSuccess, "Test setup: the account data must be valid");
        return result.Value;
    }

    private void RegisterExistingAccount()
    {
        _repository.Register(CreateAccount(RegisteredUsername, RegisteredEmail));
    }

    [Fact]
    public async Task VerifyUniqueness_EmailAndUsernameFree_ReturnsSuccess()
    {
        RegisterExistingAccount();
        Account newAccount = CreateAccount("vitormanzano", "other@example.com");

        Result result = await _policy.VerifyUniquenessAsync(newAccount);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task VerifyUniqueness_EmailInUse_ReturnsEmailAlreadyInUse()
    {
        RegisterExistingAccount();
        Account newAccount = CreateAccount("vitormanzano", RegisteredEmail);

        Result result = await _policy.VerifyUniquenessAsync(newAccount);

        Assert.True(result.IsFailure);
        Assert.Equal(AuthenticationErrors.Email.AlreadyInUse.Code, result.Error.Code);
    }

    [Fact]
    public async Task VerifyUniqueness_UsernameInUse_ReturnsUsernameAlreadyInUse()
    {
        RegisterExistingAccount();
        Account newAccount = CreateAccount(RegisteredUsername, "other@example.com");

        Result result = await _policy.VerifyUniquenessAsync(newAccount);

        Assert.True(result.IsFailure);
        Assert.Equal(AuthenticationErrors.Username.AlreadyInUse.Code, result.Error.Code);
    }

    [Fact]
    public async Task VerifyUniqueness_EmailAndUsernameInUse_ReturnsEmailErrorFirst()
    {
        RegisterExistingAccount();
        Account newAccount = CreateAccount(RegisteredUsername, RegisteredEmail);

        Result result = await _policy.VerifyUniquenessAsync(newAccount);

        Assert.True(result.IsFailure);
        Assert.Equal(AuthenticationErrors.Email.AlreadyInUse.Code, result.Error.Code);
    }
}




