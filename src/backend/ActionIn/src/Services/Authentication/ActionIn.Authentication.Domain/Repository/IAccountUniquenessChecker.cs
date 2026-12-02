using ActionIn.Authentication.Domain.ValueObjects;

namespace ActionIn.Authentication.Domain.Repository;

public interface IAccountUniquenessChecker
{
    Task<bool> EmailExistsAsync(Email email, CancellationToken ct = default);
    Task<bool> UsernameExistsAsync(Username username, CancellationToken ct = default);
}


