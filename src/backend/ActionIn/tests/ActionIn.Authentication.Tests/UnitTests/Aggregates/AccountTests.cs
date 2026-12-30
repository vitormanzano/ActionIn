using ActionIn.Authentication.Domain.Aggregates;
using ActionIn.Authentication.Domain.Errors;
using ActionIn.Authentication.Domain.Events.AccountUsernameChanged;
using ActionIn.Authentication.Domain.Events.NewAccountRegistered;
using ActionIn.Authentication.Tests.UnitTests.Infrastructure;
using ActionIn.Core.DomainObjects;
using ActionIn.Core.Results;

namespace ActionIn.Authentication.Tests.UnitTests.Aggregates;

public class AccountTests
{
    private readonly FakePasswordHasher _hasher = new();
    private const string CorrectPassword = "Secret123";

    private Account RegisteredAccount() =>
        Account.Register("vitor", "vitor@example.com", CorrectPassword, _hasher).Value;

    [Fact]
    public void Register_ValidData_ReturnsAccount()
    {
        Result<Account> result = Account.Register("vitor", "vitor@example.com", "secret123", _hasher);

        Assert.Equal("vitor", result.Value.Username.Text);
        Assert.Equal("vitor@example.com", result.Value.Email.Address);
        Assert.Equal("hashed:secret123", result.Value.Password.Hash);
    }

    [Fact]
    public void Register_InvalidUsername_ReturnsUsernameFieldError()
    {
        Result<Account> result = Account.Register("ab", "vitor@example.com", "secret123", _hasher);

        Assert.True(result.IsFailure);
        Assert.Equal(AuthenticationErrors.Account.InvalidData([]).Code, result.Error.Code);

        FieldError fieldError = Assert.Single(result.Error.FieldErrors);
        Assert.Equal(nameof(Account.Username), fieldError.Field);
        Assert.Equal(AuthenticationErrors.Username.TooShort.Code, fieldError.Code);
    }

    [Fact]
    public void Register_AllFieldsInvalid_ReturnsOneFieldErrorPerField()
    {
        Result<Account> result = Account.Register("ab", "invalid", "abc", _hasher);

        Assert.True(result.IsFailure);
        Assert.Equal(3, result.Error.FieldErrors.Count);
        Assert.Contains(result.Error.FieldErrors, f =>
            f.Field == nameof(Account.Username) && f.Code == AuthenticationErrors.Username.TooShort.Code);
        Assert.Contains(result.Error.FieldErrors, f =>
            f.Field == nameof(Account.Email) && f.Code == AuthenticationErrors.Email.InvalidFormat.Code);
        Assert.Contains(result.Error.FieldErrors, f =>
            f.Field == nameof(Account.Password) && f.Code == AuthenticationErrors.Password.TooShort.Code);
    }

    [Fact]
    public void Register_InvalidEmailWithValidPassword_StillHashesPassword()
    {
        Account.Register("vitor", "invalid", "secret123", _hasher);

        Assert.Equal(1, _hasher.HashCalls);
    }

    [Fact]
    public void Register_ValidData_AddNewAccountRegisteredEvent()
    {
        Result<Account> result = Account.Register("vitor", "vitor@example.com", "Secret123", _hasher);

        Assert.True(result.IsSuccess);

        Account account = result.Value;

        DomainEvent domainEvent = Assert.Single(account.DomainEvents);

        Assert.Equal(account.Id, domainEvent.AggregateId);
        Assert.Equal(typeof(NewAccountRegisteredEvent), domainEvent.GetType());
    }

    [Fact]
    public void VerifyPassword_CorrectPassword_ReturnsSuccess()
    {
        Account account = RegisteredAccount();

        Result result = account.VerifyPassword(CorrectPassword, _hasher);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void VerifyPassword_WrongPassword_ReturnsFailure()
    {
        Account account = RegisteredAccount();

        Result result = account.VerifyPassword("WrongPassword", _hasher);

        Assert.True(result.IsFailure);
        Assert.Equal(AuthenticationErrors.Account.InvalidCredentials.Code, result.Error.Code);
    }

    [Fact]
    public void ChangePassword_CorrectCurrentPassword_ReturnsSuccess()
    {
        Account account = RegisteredAccount();
        string newPassword = "newPassword";

        Result result = account.ChangePassword(CorrectPassword, newPassword, _hasher);

        Assert.True(result.IsSuccess);

        Result verifyNewPassword = account.VerifyPassword(newPassword, _hasher);

        Assert.True(verifyNewPassword.IsSuccess);

        Result oldPasswordDontWork = account.VerifyPassword(CorrectPassword, _hasher);
        Assert.True(oldPasswordDontWork.IsFailure);
    }

    [Fact]
    public void ChangePassword_WrongCurrentPassword_ReturnsCurrentPasswordFieldError()
    {
        Account account = RegisteredAccount();
        string newPassword = "newPassword";

        Result result = account.ChangePassword("WrongPassword", newPassword, _hasher);

        Assert.True(result.IsFailure);
        Assert.Equal(AuthenticationErrors.Account.InvalidData([]).Code, result.Error.Code);

        FieldError fieldError = Assert.Single(result.Error.FieldErrors);
        Assert.Equal("CurrentPassword", fieldError.Field);
        Assert.Equal(AuthenticationErrors.Password.CurrentIncorrect.Code, fieldError.Code);

        Assert.True(account.VerifyPassword(newPassword, _hasher).IsFailure);
        Assert.True(account.VerifyPassword(CorrectPassword, _hasher).IsSuccess);
    }

    [Fact]
    public void ChangePassword_InvalidNewPassword_ReturnsNewPasswordFieldError()
    {
        Account account = RegisteredAccount();
        string newPassword = "new";

        Result result = account.ChangePassword(CorrectPassword, newPassword, _hasher);

        Assert.True(result.IsFailure);
        Assert.Equal(AuthenticationErrors.Account.InvalidData([]).Code, result.Error.Code);

        FieldError fieldError = Assert.Single(result.Error.FieldErrors);
        Assert.Equal("NewPassword", fieldError.Field);
        Assert.Equal(AuthenticationErrors.Password.TooShort.Code, fieldError.Code);

        Assert.True(account.VerifyPassword(newPassword, _hasher).IsFailure);
        Assert.True(account.VerifyPassword(CorrectPassword, _hasher).IsSuccess);
    }

    [Fact]
    public void ChangeUsername_ValidUsername_ReturnsSuccessAndRaiseAccountChangedUsernameEvent()
    {
        Account account = RegisteredAccount();
        account.ClearDomainEvents();
        string newUsername = "John";

        Result result = account.ChangeUsername(newUsername);
        Assert.True(result.IsSuccess);
        Assert.Equal(newUsername, account.Username.Text);

        var accountUsernameChangedEvent = Assert.IsType<AccountUsernameChangedEvent>(Assert.Single(account.DomainEvents));

        Assert.Equal(newUsername, accountUsernameChangedEvent.NewUsername);
        Assert.Equal(account.Id, accountUsernameChangedEvent.AggregateId);
    }

    [Fact]
    public void ChangeUsername_SameUsername_ReturnsSuccessAndDontRaiseAccountChangedUsernameEvent()
    {
        Account account = RegisteredAccount();
        account.ClearDomainEvents();
        string newUsername = "vitor";

        Result result = account.ChangeUsername(newUsername);
        Assert.True(result.IsSuccess);

        Assert.Empty(account.DomainEvents);
    }

    [Fact]
    public void ChangeUsername_InvalidUsername_ReturnsFailure()
    {
        Account account = RegisteredAccount();
        account.ClearDomainEvents();
        string newUsername = "Jon";

        Result result = account.ChangeUsername(newUsername);
        Assert.True(result.IsFailure);
        Assert.Equal(AuthenticationErrors.Account.InvalidData([]).Code, result.Error.Code);

        Assert.Equal("vitor", account.Username.Text);
        FieldError fieldError = Assert.Single(result.Error.FieldErrors);
        Assert.Equal("Username", fieldError.Field);
        Assert.Equal(AuthenticationErrors.Username.TooShort.Code, fieldError.Code);
        Assert.Empty(account.DomainEvents);
    }
}
