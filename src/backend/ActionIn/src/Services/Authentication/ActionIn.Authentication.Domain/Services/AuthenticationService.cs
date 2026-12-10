using ActionIn.Authentication.Domain.Aggregates;
using ActionIn.Authentication.Domain.Hasher;
using ActionIn.Core.Results;

namespace ActionIn.Authentication.Domain.Services;

public class AuthenticationService(IPasswordHasher passwordHasher, IAccountUniquenessPolicy accountUniquenessPolicy) : IAuthenticationService
{
    public async Task<Result<Account>> RegisterAsync(string username, string email, string password)
    {
        Result<Account> result = Account.Register(username, email, password, passwordHasher);

        if (result.IsFailure)
            return Result<Account>.Failure(result.Error);

        Account account = result.Value;

        Result uniquenessResult = await accountUniquenessPolicy.VerifyUniquenessAsync(account);
        if (uniquenessResult.IsFailure)
            return Result<Account>.Failure(uniquenessResult.Error);

        return Result<Account>.Success(account);
    }
}
