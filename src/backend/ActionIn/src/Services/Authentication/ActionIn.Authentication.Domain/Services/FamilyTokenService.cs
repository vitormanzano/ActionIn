using ActionIn.Authentication.Domain.Repository;

namespace ActionIn.Authentication.Domain.Services;

public sealed class FamilyTokenService(IRefreshTokenRepository refreshTokenRepository) : IFamilyTokenService
{
    public async Task RevokeFamilyAsync(Guid familyId, DateTimeOffset now, CancellationToken ct = default)
    {
        var tokens = await refreshTokenRepository.GetUnrevokedByFamilyAsync(familyId, ct);

        foreach (var token in tokens)
        {
            _ = token.Revoke(now);
        }
    }
}
