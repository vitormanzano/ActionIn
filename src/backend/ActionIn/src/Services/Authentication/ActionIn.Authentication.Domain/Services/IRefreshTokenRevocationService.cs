using ActionIn.Core.DomainObjects;

namespace ActionIn.Authentication.Domain.Services;

public interface IRefreshTokenRevocationService
{
    Task RevokeFamilyAsync(Guid familyId, DateTimeOffset now, CancellationToken ct = default);
    Task RevokeAllByAccountAsync(UserId accountId, DateTimeOffset now, CancellationToken ct = default);
}
