using ActionIn.Authentication.Domain;
using ActionIn.Authentication.Domain.Repository;
using ActionIn.Authentication.Domain.ValueObjects;
using ActionIn.Core.Data;
using Microsoft.EntityFrameworkCore;

namespace ActionIn.Authentication.Data.Repository;

public class AuthenticationRepository(AuthenticationContext context) : IAuthenticationRepository
{
    public IUnitOfWork UnitOfWork => context;

    public void Register(Account account)
    {
        context.Accounts.Add(account);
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
}
