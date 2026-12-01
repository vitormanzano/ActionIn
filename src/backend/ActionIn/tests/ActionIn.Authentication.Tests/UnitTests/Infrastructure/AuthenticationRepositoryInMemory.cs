using ActionIn.Authentication.Domain;
using ActionIn.Authentication.Domain.Repository;
using ActionIn.Authentication.Domain.ValueObjects;
using ActionIn.Core.Data;

namespace ActionIn.Authentication.Tests.UnitTests.Infrastructure;

public class AuthenticationRepositoryInMemory : IAuthenticationRepository
{
    private readonly List<Account> _accounts = [];
    public IReadOnlyList<Account> Accounts => _accounts.AsReadOnly();

    public IUnitOfWork UnitOfWork => new FakeUnitOfWork();
    public void Register(Account account)
    {
        _accounts.Add(account);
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
}


