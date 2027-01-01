using ActionIn.Authentication.Domain.Aggregates;
using ActionIn.Authentication.Domain.Repository;
using ActionIn.Authentication.Domain.ValueObjects;
using ActionIn.Core.Data;

namespace ActionIn.Authentication.Tests.UnitTests.Infrastructure;

public class AuthenticationRepositoryInMemory(IUnitOfWork? unitOfWork = null) : IAuthenticationRepository, IAccountUniquenessChecker
{
    private readonly List<Account> _accounts = [];
    public IReadOnlyList<Account> Accounts => _accounts.AsReadOnly();

    public IUnitOfWork UnitOfWork { get; } = unitOfWork ?? new FakeUnitOfWork();

    public void Register(Account account)
    {
        _accounts.Add(account);
    }

    public async Task<Account?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        return Accounts
            .FirstOrDefault(a => a.Id == id);
    }

    public async Task<Account?> GetByUsernameAsync(Username username)
    {
        return Accounts
            .FirstOrDefault(a => a.Username == username);
    }
    public async Task<Account?> GetByEmailAsync(Email email)
    {
        return Accounts
            .FirstOrDefault(a => a.Email == email);
    }

    public async Task<bool> EmailExistsAsync(Email email, CancellationToken ct = default)
    {
        return Accounts.Any(a => a.Email == email);
    }

    public async Task<bool> UsernameExistsAsync(Username username, CancellationToken ct = default)
    {
        return Accounts.Any(a => a.Username == username);
    }
}


