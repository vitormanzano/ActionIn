using ActionIn.Authentication.Domain.Aggregates;
using ActionIn.Authentication.Domain.Errors;
using ActionIn.Core.Results;

namespace ActionIn.Authentication.Domain.Services;

public sealed class RefreshTokenRotationService(IRefreshTokenRevocationService revocationService) : IRefreshTokenRotationService
{
    public async Task<Result<RefreshToken>> RotateAsync(RefreshToken current,
        string newHash,
        DateTimeOffset now,
        TimeSpan lifetime,
        CancellationToken ct = default)
    {
        if (current.IsRevoked)
        {
            await revocationService.RevokeFamilyAsync(current.FamilyId, now, ct);
            return Result<RefreshToken>.Failure(AuthenticationErrors.RefreshToken.AlreadyRevoked);
        }

        return current.Rotate(newHash, now, lifetime);
    }
}
