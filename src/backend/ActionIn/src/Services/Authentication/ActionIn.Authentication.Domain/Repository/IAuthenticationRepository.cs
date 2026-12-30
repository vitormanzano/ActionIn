using ActionIn.Authentication.Domain.Aggregates;
using ActionIn.Authentication.Domain.ValueObjects;
using ActionIn.Core.Data;

namespace ActionIn.Authentication.Domain.Repository;

public interface IAuthenticationRepository : IRepository<Account>
{
    void Register(Account account);
    Task<Account?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<Account?> GetByUsernameAsync(Username username);
    Task<Account?> GetByEmailAsync(Email email);
}
