using ActionIn.Authentication.Domain.Errors;
using ActionIn.Authentication.Domain.Hasher;
using ActionIn.Authentication.Domain.Repository;
using ActionIn.Authentication.Domain.Services;
using ActionIn.Core.Messages.Commands;
using ActionIn.Core.Results;

namespace ActionIn.Authentication.Application.Commands.EditAccount;

public sealed class EditAccountCommandHandler(IAuthenticationRepository repository,
                                             IPasswordHasher passwordHasher,
                                             TimeProvider timeProvider,
                                             IRefreshTokenRevocationService revocationService) : ICommandHandler<EditAccountCommand>
{
    public async Task<Result> Handle(EditAccountCommand command, CancellationToken ct = default)
    {
        var account = await repository.GetByIdAsync(command.UserId.Value, ct);

        if (account is null)
            return Result.Failure(AuthenticationErrors.Account.NotFound);

        List<FieldError> fieldErrors = [];

        if (command.Username is not null)
        {
            var usernameResult = account.ChangeUsername(command.Username);

            if (usernameResult.IsFailure)
                fieldErrors.AddRange(usernameResult.Error.FieldErrors);
        }

        if (command.NewPassword is not null)
        {
            var passwordResult = account.ChangePassword(command.CurrentPassword, command.NewPassword, passwordHasher);
            if (passwordResult.IsFailure)
                fieldErrors.AddRange(passwordResult.Error.FieldErrors);
        }

        if (fieldErrors.Count > 0)
            return Result.Failure(AuthenticationErrors.Account.InvalidData(fieldErrors));

        if (command.NewPassword is not null)
            await revocationService.RevokeAllByAccountAsync(command.UserId, timeProvider.GetUtcNow(), ct);

        // Saves the account and the revoked tokens together: both repositories share the unit of work
        return await repository.UnitOfWork.Commit(ct);
    }
}


