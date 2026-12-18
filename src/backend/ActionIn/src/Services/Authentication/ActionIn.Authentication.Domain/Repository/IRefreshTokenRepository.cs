using ActionIn.Authentication.Domain.Aggregates;
using ActionIn.Core.Data;

namespace ActionIn.Authentication.Domain.Repository;

public interface IRefreshTokenRepository : IRepository<RefreshToken>
{
    void Register(RefreshToken token);
    Task<RefreshToken?> GetByHashAsync(string hash, CancellationToken ct = default);
    Task<IReadOnlyList<RefreshToken>> GetActiveByFamilyAsync(Guid familyId, CancellationToken ct = default);


}


