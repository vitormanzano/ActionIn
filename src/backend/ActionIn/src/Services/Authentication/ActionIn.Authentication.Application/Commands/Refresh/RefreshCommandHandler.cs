using ActionIn.Authentication.Application.Token;
using ActionIn.Authentication.Domain.Aggregates;
using ActionIn.Authentication.Domain.Errors;
using ActionIn.Authentication.Domain.Repository;
using ActionIn.Authentication.Domain.Services;
using ActionIn.Core.Messages.Commands;
using ActionIn.Core.Results;
using Microsoft.Extensions.Options;

namespace ActionIn.Authentication.Application.Commands.Refresh;

public sealed class RefreshCommandHandler(IRefreshTokenRepository refreshTokenRepository,
                                   ITokenProvider tokenProvider,
                                   IRefreshTokenRotationService rotationService,
                                   TimeProvider timeProvider,
                                   IOptions<RefreshTokenSettings> refreshTokenOptions) : ICommandHandler<RefreshCommand, RefreshResult>
{

    private readonly RefreshTokenSettings _settings = refreshTokenOptions.Value;
    public async Task<Result<RefreshResult>> Handle(RefreshCommand command, CancellationToken ct = default)
    {
        string tokenHash = tokenProvider.HashRefreshToken(command.RefreshToken);

        RefreshToken? existing = await refreshTokenRepository.GetByHashAsync(tokenHash, ct);

        if (existing is null)
            return Result<RefreshResult>.Failure(AuthenticationErrors.RefreshToken.NotFound);

        var secret = tokenProvider.GenerateRefreshToken();

        var rotateResult = await rotationService.RotateAsync(existing, secret.Hash, timeProvider.GetUtcNow(), _settings.Lifetime, ct);

        if (rotateResult.IsFailure)
        {
            // A refused rotation can still have changes to save: reusing a revoked token revokes its whole family.
            // Without this commit the client gets the same 401, but the family stays active in the database.
            var refulsalCommit = await refreshTokenRepository.UnitOfWork.Commit(ct);
            return Result<RefreshResult>.Failure(refulsalCommit.IsFailure ? refulsalCommit.Error : rotateResult.Error);
        }

        var accessToken = tokenProvider.GenerateAccessToken(existing.AccountId);

        refreshTokenRepository.Register(rotateResult.Value);

        var commitResult = await refreshTokenRepository.UnitOfWork.Commit(ct);

        if (commitResult.IsFailure)
            return Result<RefreshResult>.Failure(commitResult.Error);

        return Result<RefreshResult>.Success(new(accessToken, secret.Token, rotateResult.Value.ExpiresAt));
    }
}
