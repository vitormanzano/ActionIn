using ActionIn.Authentication.Application.Commands.EditAccount;
using ActionIn.Authentication.Domain.Errors;
using ActionIn.Core.DomainObjects;

namespace ActionIn.Authentication.Tests.UnitTests.Commands.EditAccount;

public sealed class EditAccountCommandValidatorTests
{
    private const string CurrentPassword = "Secret123";
    private const string Username = "vitor";
    private const string NewPassword = "NewSecret123";

    private readonly EditAccountCommandValidator _validator = new();

    private static EditAccountCommand CreateCommand(string? currentPassword, string? username, string? newPassword) =>
        new(UserId.Create(Guid.NewGuid()), currentPassword, username, newPassword);

    [Theory]
    [InlineData(null, Username, null)]
    [InlineData(CurrentPassword, null, NewPassword)]
    [InlineData(CurrentPassword, Username, NewPassword)]
    public void Validate_RequiredFieldsSent_IsValid(string? currentPassword, string? username, string? newPassword)
    {
        var result = _validator.Validate(CreateCommand(currentPassword, username, newPassword));

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Validate_NewPasswordWithoutCurrentPassword_ReturnsErrorOnCurrentPassword(string? currentPassword)
    {
        var result = _validator.Validate(CreateCommand(currentPassword, null, NewPassword));

        var error = Assert.Single(result.Errors);
        Assert.Equal(nameof(EditAccountCommand.CurrentPassword), error.PropertyName);
        Assert.Equal(AuthenticationErrors.Password.Empty.Code, error.ErrorCode);
    }

    [Fact]
    public void Validate_NothingToUpdate_ReturnsErrorOnAccount()
    {
        var result = _validator.Validate(CreateCommand(null, null, null));

        var error = Assert.Single(result.Errors);
        Assert.Equal("Account", error.PropertyName);
        Assert.Equal(AuthenticationErrors.Account.EmptyUsernameOrPassword.Code, error.ErrorCode);
    }
}
