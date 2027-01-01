using ActionIn.Authentication.Domain.Aggregates;
using ActionIn.Authentication.Domain.Repository;
using ActionIn.Authentication.Domain.ValueObjects;
using ActionIn.Core.Data;
using Microsoft.EntityFrameworkCore;

namespace ActionIn.Authentication.Data.Repository;

public class AuthenticationRepository(AuthenticationContext context) : IAuthenticationRepository, IAccountUniquenessChecker
{
    public IUnitOfWork UnitOfWork => context;

    public void Register(Account account)
    {
        context.Accounts.Add(account);
    }

    public async Task<Account?> GetByIdAsync(Guid id, CancellationToken ct)
    {
        return await context.Accounts
            .FindAsync([id], ct);
    }

    public async Task<Account?> GetByUsernameAsync(Username username)
    {
        return await context.Accounts
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Username == username);
    }

    public async Task<Account?> GetByEmailAsync(Email email)
    {
        return await context.Accounts
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Email == email);
    }

    public Task<bool> EmailExistsAsync(Email email, CancellationToken ct = default)
    {
        return context.Accounts
            .AnyAsync(a => a.Email == email, ct);
    }

    public Task<bool> UsernameExistsAsync(Username username, CancellationToken ct = default)
    {
        return context.Accounts
            .AnyAsync(a => a.Username == username, ct);
    }
}
