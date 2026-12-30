using ActionIn.Authentication.Domain.Aggregates;
using ActionIn.Authentication.Domain.Repository;
using ActionIn.Core.Data;
using ActionIn.Core.DomainObjects;
using Microsoft.EntityFrameworkCore;

namespace ActionIn.Authentication.Data.Repository;

public sealed class RefreshTokenRepository(AuthenticationContext context) : IRefreshTokenRepository
{
    public IUnitOfWork UnitOfWork => context;

    public void Register(RefreshToken token)
    {
        context.RefreshTokens.Add(token);
    }

    public async Task<RefreshToken?> GetByHashAsync(string hash, CancellationToken ct = default)
    {
        return await context.RefreshTokens.FirstOrDefaultAsync(r => r.Hash == hash, ct);
    }

    public async Task<IReadOnlyList<RefreshToken>> GetUnrevokedByFamilyAsync(Guid familyId, CancellationToken ct = default)
    {
        return await context.RefreshTokens
          .Where(r => r.FamilyId == familyId && r.RevokedAt == null)
          .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<RefreshToken>> GetUnrevokedByAccountAsync(UserId accountId, CancellationToken ct = default)
    {
        return await context.RefreshTokens
          .Where(r => r.AccountId == accountId && r.RevokedAt == null)
          .ToListAsync(ct);
    }
}


