using ActionIn.Authentication.Domain.Errors;
using ActionIn.Authentication.Domain.Hasher;
using ActionIn.Authentication.Domain.Repository;
using ActionIn.Authentication.Domain.ValueObjects;
using ActionIn.Core.Results;

namespace ActionIn.Authentication.Domain.Services;

public class AuthenticationService(IAuthenticationRepository authenticationRepository, IPasswordHasher passwordHasher, IAccountUniquenessPolicy accountUniquenessPolicy) : IAuthenticationService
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

    public async Task<Result> LoginAsync(string email, string password)
    {
        var emailResult = Email.Create(email);

        if (emailResult.IsFailure)
            return Result.Failure(emailResult.Error);

        var account = await authenticationRepository.GetByEmailAsync(emailResult.Value);

        if (account is null)
            return Result.Failure(AuthenticationErrors.Account.InvalidCredentials);

        var isPasswordValid = passwordHasher.Verify(password: password, hashedPassword: account.Password.Hash);

        if (!isPasswordValid)
            return Result.Failure(AuthenticationErrors.Account.InvalidCredentials);

        return Result.Success();
    }
}


