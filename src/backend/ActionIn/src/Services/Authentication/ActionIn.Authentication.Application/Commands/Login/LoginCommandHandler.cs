using ActionIn.Authentication.Application.Token;
using ActionIn.Authentication.Domain.Aggregates;
using ActionIn.Authentication.Domain.Errors;
using ActionIn.Authentication.Domain.Hasher;
using ActionIn.Authentication.Domain.Repository;
using ActionIn.Authentication.Domain.ValueObjects;
using ActionIn.Core.DomainObjects;
using ActionIn.Core.Messages.Commands;
using ActionIn.Core.Results;
using Microsoft.Extensions.Options;

namespace ActionIn.Authentication.Application.Commands.Login;

public sealed class LoginCommandHandler(IAuthenticationRepository authenticationRepository,
    TimeProvider timeProvider,
    IOptions<RefreshTokenSettings> refreshTokenOptions,
    IRefreshTokenRepository refreshTokenRepository,
    ITokenProvider tokenProvider,
    IPasswordHasher passwordHasher) : ICommandHandler<LoginCommand, LoginResult>
{
    private readonly RefreshTokenSettings _settings = refreshTokenOptions.Value;

    // Hash of a random, discarded password, produced once by PasswordHasher. When the e-mail is
    // unknown, the password is checked against it so both failures run the same PBKDF2 work.
    private static readonly Password DummyPassword = Password.FromHash(
        "64F3490535D3A4D1C6F1DAA8EE7A234D7CAC9BD5346F9109AFAC2D532B041171-D31F91991523EEA1C73C0BC7DB75A77F");

    public async Task<Result<LoginResult>> Handle(LoginCommand command, CancellationToken ct)
    {
        var emailResult = Email.Create(command.Email);

        var account = emailResult.IsSuccess
            ? await authenticationRepository.GetByEmailAsync(emailResult.Value)
            : null;

        var passwordResult = account is null
            ? DummyPassword.Verify(command.Password, passwordHasher)
            : account.VerifyPassword(command.Password, passwordHasher);

        if (account is null || passwordResult.IsFailure)
            return Result<LoginResult>.Failure(AuthenticationErrors.Account.InvalidCredentials);

        var userId = UserId.Create(account.Id);

        var accessToken = tokenProvider.GenerateAccessToken(userId);

        var secret = tokenProvider.GenerateRefreshToken();

        var refresh = RefreshToken.Issue(secret.Hash, userId, timeProvider.GetUtcNow(), _settings.Lifetime);

        refreshTokenRepository.Register(refresh);
        var commitResult = await refreshTokenRepository.UnitOfWork.Commit(ct);

        if (commitResult.IsFailure)
            return Result<LoginResult>.Failure(commitResult.Error);

        return Result<LoginResult>.Success(new(accessToken, secret.Token, refresh.ExpiresAt));
    }
}
