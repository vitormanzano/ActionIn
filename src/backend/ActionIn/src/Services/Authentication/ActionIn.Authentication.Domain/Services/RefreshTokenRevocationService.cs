using ActionIn.Authentication.Domain.Aggregates;
using ActionIn.Authentication.Domain.Repository;
using ActionIn.Core.DomainObjects;

namespace ActionIn.Authentication.Domain.Services;

public sealed class RefreshTokenRevocationService(IRefreshTokenRepository refreshTokenRepository) : IRefreshTokenRevocationService
{
    public async Task RevokeFamilyAsync(Guid familyId, DateTimeOffset now, CancellationToken ct = default)
    {
        Revoke(await refreshTokenRepository.GetUnrevokedByFamilyAsync(familyId, ct), now);
    }

    public async Task RevokeAllByAccountAsync(UserId accountId, DateTimeOffset now, CancellationToken ct = default)
    {
        Revoke(await refreshTokenRepository.GetUnrevokedByAccountAsync(accountId, ct), now);
    }

    private static void Revoke(IReadOnlyList<RefreshToken> tokens, DateTimeOffset now)
    {
        foreach (var token in tokens)
        {
            _ = token.Revoke(now);
        }
    }
}
