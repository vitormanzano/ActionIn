using ActionIn.Authentication.Domain.Aggregates;
using ActionIn.Authentication.Domain.Errors;
using ActionIn.Authentication.Domain.Repository;
using ActionIn.Core.Results;

namespace ActionIn.Authentication.Domain.Services;

public class RefreshTokenRotationService(IRefreshTokenRepository refreshTokenRepository) : IRefreshTokenRotationService
{
    public async Task<Result<RefreshToken>> RotateAsync(RefreshToken current, string newHash, DateTimeOffset now, TimeSpan lifetime, CancellationToken ct = default)
    {
        var rotation = current.Rotate(newHash, now, lifetime);

        if (rotation.IsFailure && rotation.Error.Code == AuthenticationErrors.RefreshToken.AlreadyRevoked.Code)
            await RevokeActiveTokensAsync(current.FamilyId, now, ct);

        return rotation;
    }

    private async Task RevokeActiveTokensAsync(Guid familyId, DateTimeOffset now, CancellationToken ct = default)
    {
        var activeTokens = await refreshTokenRepository.GetActiveByFamilyAsync(familyId, ct);

        foreach (var token in activeTokens)
        {
            token.Revoke(now);
        }
    }


}


