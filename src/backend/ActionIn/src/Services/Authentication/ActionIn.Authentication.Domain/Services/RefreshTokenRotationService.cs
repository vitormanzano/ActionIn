using ActionIn.Authentication.Domain.Aggregates;
using ActionIn.Authentication.Domain.Errors;
using ActionIn.Core.Results;

namespace ActionIn.Authentication.Domain.Services;

public class RefreshTokenRotationService(IFamilyTokenService familyTokenService) : IRefreshTokenRotationService
{
    public async Task<Result<RefreshToken>> RotateAsync(RefreshToken current, string newHash, DateTimeOffset now, TimeSpan lifetime, CancellationToken ct = default)
    {
        var rotation = current.Rotate(newHash, now, lifetime);

        if (rotation.IsFailure && rotation.Error.Code == AuthenticationErrors.RefreshToken.AlreadyRevoked.Code)
            await familyTokenService.RevokeFamilyAsync(current.FamilyId, now, ct);

        return rotation;
    }
}


