using ActionIn.Authentication.Domain.Aggregates;
using ActionIn.Core.Results;

namespace ActionIn.Authentication.Domain.Services;

public interface IRefreshTokenRotationService
{
    Task<Result<RefreshToken>> RotateAsync(RefreshToken refreshToken, string newHash, DateTimeOffset now, TimeSpan lifetime, CancellationToken ct = default);
}


