using ActionIn.Authentication.Application.Token;
using ActionIn.Authentication.Domain.Repository;
using ActionIn.Authentication.Domain.Services;
using ActionIn.Core.Messages.Commands;
using ActionIn.Core.Results;

namespace ActionIn.Authentication.Application.Commands.Logout;

public sealed class LogoutCommandHandler(IRefreshTokenRepository refreshTokenRepository,
                                        ITokenProvider tokenProvider,
                                        TimeProvider timeProvider,
                                        IFamilyTokenService familyTokenService) : ICommandHandler<LogoutCommand>
{
    public async Task<Result> Handle(LogoutCommand command, CancellationToken ct = default)
    {
        var hash = tokenProvider.HashRefreshToken(command.RefreshToken);

        var existing = await refreshTokenRepository.GetByHashAsync(hash, ct);

        if (existing is null || existing.AccountId != command.AccountId)
            return Result.Success();

        DateTimeOffset now = timeProvider.GetUtcNow();

        await familyTokenService.RevokeFamilyAsync(existing.FamilyId, now, ct);

        return await refreshTokenRepository.UnitOfWork.Commit(ct);
    }
}


