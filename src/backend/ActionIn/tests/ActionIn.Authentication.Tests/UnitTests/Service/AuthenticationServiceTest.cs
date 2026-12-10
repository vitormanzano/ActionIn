using ActionIn.Authentication.Domain.Aggregates;
using ActionIn.Authentication.Domain.Errors;
using ActionIn.Authentication.Domain.Services;
using ActionIn.Authentication.Tests.UnitTests.Infrastructure;
using ActionIn.Core.Results;

namespace ActionIn.Authentication.Tests.UnitTests.Service;

public sealed class AuthenticationServiceTest
{
    private const string RegisteredUsername = "vitor";
    private const string RegisteredEmail = "vitor@example.com";
    private const string Password = "Secret123";

    private readonly AuthenticationRepositoryInMemory _repository = new();
    private readonly FakePasswordHasher _hasher = new();

    private readonly AuthenticationService _service;

    public AuthenticationServiceTest()
    {
        var uniquenessPolicy = new AccountUniquenessPolicy(_repository);
        _service = new AuthenticationService(_hasher, uniquenessPolicy);
    }

    private void RegisterExistingAccount()
    {
        Result<Account> result = Account.Register(RegisteredUsername, RegisteredEmail, Password, _hasher);

        Assert.True(result.IsSuccess, "Test setup: the account data must be valid");
        _repository.Register(result.Value);
    }

    [Fact]
    public async Task Register_ValidAndFreeData_ReturnsAccount()
    {
        Result<Account> result = await _service.RegisterAsync("maria", "maria@example.com", Password);

        Assert.True(result.IsSuccess);
        Assert.Equal("maria", result.Value.Username.Text);
        Assert.Equal("maria@example.com", result.Value.Email.Address);
    }

    [Fact]
    public async Task Register_InvalidData_ReturnsInvalidData()
    {
        Result<Account> result = await _service.RegisterAsync("ab", "maria@example.com", Password);

        Assert.True(result.IsFailure);
        Assert.Equal(AuthenticationErrors.Account.InvalidData([]).Code, result.Error.Code);
    }

    [Fact]
    public async Task Register_EmailInUse_ReturnsEmailAlreadyInUse()
    {
        RegisterExistingAccount();

        Result<Account> result = await _service.RegisterAsync("maria", RegisteredEmail, Password);

        Assert.True(result.IsFailure);
        Assert.Equal(AuthenticationErrors.Email.AlreadyInUse.Code, result.Error.Code);
    }

    [Fact]
    public async Task Register_InvalidDataAndEmailInUse_ReturnsInvalidDataFirst()
    {
        RegisterExistingAccount();

        Result<Account> result = await _service.RegisterAsync("ab", RegisteredEmail, Password);

        Assert.True(result.IsFailure);
        Assert.Equal(AuthenticationErrors.Account.InvalidData([]).Code, result.Error.Code);
    }
}


