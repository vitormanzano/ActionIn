using ActionIn.Authentication.Domain.Aggregates;
using ActionIn.Core.Data;
using ActionIn.Core.DomainObjects;

namespace ActionIn.Authentication.Domain.Repository;

public interface IRefreshTokenRepository : IRepository<RefreshToken>
{
    void Register(RefreshToken token);
    Task<RefreshToken?> GetByHashAsync(string hash, CancellationToken ct = default);
    Task<IReadOnlyList<RefreshToken>> GetUnrevokedByFamilyAsync(Guid familyId, CancellationToken ct = default);
    Task<IReadOnlyList<RefreshToken>> GetUnrevokedByAccountAsync(UserId accountId, CancellationToken ct = default);
}
