using ActionIn.Authentication.Domain.Aggregates;
using ActionIn.Authentication.Domain.Errors;
using ActionIn.Authentication.Domain.Repository;
using ActionIn.Core.Results;

namespace ActionIn.Authentication.Domain.Services;

public sealed class AccountUniquenessPolicy(IAccountUniquenessChecker accountUniquenessChecker) : IAccountUniquenessPolicy
{
    public async Task<Result> VerifyUniquenessAsync(Account account, CancellationToken ct = default)
    {
        bool emailExists = await accountUniquenessChecker.EmailExistsAsync(account.Email, ct);
        if (emailExists)
            return Result.Failure(AuthenticationErrors.Email.AlreadyInUse);

        bool usernameExists = await accountUniquenessChecker.UsernameExistsAsync(account.Username, ct);
        if (usernameExists)
            return Result.Failure(AuthenticationErrors.Username.AlreadyInUse);

        return Result.Success();
    }
}


