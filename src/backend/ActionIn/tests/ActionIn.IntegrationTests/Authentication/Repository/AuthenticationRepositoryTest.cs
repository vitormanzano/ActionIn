using ActionIn.Authentication.Data.Repository;
using ActionIn.Authentication.Domain.Aggregates;
using ActionIn.Authentication.Domain.ValueObjects;
using ActionIn.Core.Results;
using ActionIn.IntegrationTests.Infrastructure;

namespace ActionIn.IntegrationTests.Authentication.Repository;

[Collection(PostgreSqlCollection.Name)]
public class AuthenticationRepositoryTest(PostgreSqlFixture postgres) : IAsyncLifetime
{
    private readonly FakePasswordHasher _hasher = new();

    public Task InitializeAsync() => postgres.CleanTableAccountsAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    private Account CreateAccount(string username = "vitor", string email = "vitor@example.com")
        => Account.Register(username, email, "Secret123", _hasher).Value;

    private async Task<Result> SaveAsync(Account account)
    {
        await using var context = postgres.CreateDbContext();
        var repository = new AuthenticationRepository(context);

        repository.Register(account);
        return await repository.UnitOfWork.Commit();
    }

    [Fact]
    public async Task Register_ThenGetByEmail_ReturnsThePersistedAccount()
    {
        var account = CreateAccount();
        var saved = await SaveAsync(account);

        Assert.True(saved.IsSuccess);

        await using var context = postgres.CreateDbContext();
        var repository = new AuthenticationRepository(context);

        var found = await repository.GetByEmailAsync(account.Email);

        Assert.NotNull(found);
        Assert.Equal(account.Id, found.Id);
        Assert.Equal(account.Username, found.Username);
        Assert.Equal(account.Email, found.Email);
        Assert.Equal(account.Password, found.Password);
    }

    [Fact]
    public async Task Register_ThenGetByUsername_ReturnsThePersistedAccount()
    {
        var account = CreateAccount();
        var saved = await SaveAsync(account);

        Assert.True(saved.IsSuccess);

        await using var context = postgres.CreateDbContext();
        var repository = new AuthenticationRepository(context);

        var found = await repository.GetByUsernameAsync(account.Username);

        Assert.NotNull(found);
        Assert.Equal(account.Id, found.Id);
    }

    [Fact]
    public async Task GetByEmail_WhenAccountDoesNotExist_ReturnsNull()
    {
        await using var context = postgres.CreateDbContext();
        var repository = new AuthenticationRepository(context);

        var found = await repository.GetByEmailAsync(CreateAccount().Email);

        Assert.Null(found);
    }

    [Fact]
    public async Task Commit_WithDuplicatedEmail_ReturnsEmailAlreadyInUse()
    {
        await SaveAsync(CreateAccount(username: "vitor"));

        var result = await SaveAsync(CreateAccount(username: "other"));

        Assert.True(result.IsFailure);
        Assert.Equal("Email.AlreadyInUse", result.Error.Code);
    }

    [Fact]
    public async Task Commit_WithDuplicatedUsername_ReturnsUsernameAlreadyInUse()
    {
        await SaveAsync(CreateAccount(email: "vitor@example.com"));

        var result = await SaveAsync(CreateAccount(email: "other@example.com"));

        Assert.True(result.IsFailure);
        Assert.Equal("Username.AlreadyInUse", result.Error.Code);
    }

    [Fact]
    public async Task EmailExistsAsync_WithEmailAlreadyInUse_ReturnsTrue()
    {
        var account = CreateAccount();
        await SaveAsync(account);

        await using var context = postgres.CreateDbContext();
        var repository = new AuthenticationRepository(context);

        var emailExists = await repository.EmailExistsAsync(account.Email);

        Assert.True(emailExists);
    }

    [Fact]
    public async Task EmailExistsAsync_WithEmailNotInUse_ReturnsFalse()
    {
        var account = CreateAccount();
        var saved = await SaveAsync(account);

        Assert.True(saved.IsSuccess);

        await using var context = postgres.CreateDbContext();
        var repository = new AuthenticationRepository(context);

        var emailExists = await repository.EmailExistsAsync(Email.Create("other@example.com").Value);

        Assert.False(emailExists);
    }

    [Fact]
    public async Task UsernameExistsAsync_WithUsernameAlreadyInUse_ReturnsTrue()
    {
        var account = CreateAccount();
        await SaveAsync(account);

        await using var context = postgres.CreateDbContext();
        var repository = new AuthenticationRepository(context);

        var usernameExists = await repository.UsernameExistsAsync(account.Username);

        Assert.True(usernameExists);
    }

    [Fact]
    public async Task UsernameExistsAsync_WithUsernameNotInUse_ReturnsFalse()
    {
        var account = CreateAccount();
        var saved = await SaveAsync(account);

        Assert.True(saved.IsSuccess);

        await using var context = postgres.CreateDbContext();
        var repository = new AuthenticationRepository(context);

        var usernameExists = await repository.UsernameExistsAsync(Username.Create("vitormanzano").Value);

        Assert.False(usernameExists);
    }
}
