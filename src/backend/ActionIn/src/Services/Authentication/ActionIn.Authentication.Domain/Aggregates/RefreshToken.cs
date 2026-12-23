using ActionIn.Authentication.Domain.Errors;
using ActionIn.Core.DomainObjects;
using ActionIn.Core.Results;

namespace ActionIn.Authentication.Domain.Aggregates;

public sealed class RefreshToken : AggregateRoot
{
    /// <summary>
    /// SHA-256 (32 bytes) encoded as hex.
    /// </summary>
    public const int HashLength = 64;

    public string Hash { get; } = null!;
    public UserId AccountId { get; }
    public Guid FamilyId { get; }
    public DateTimeOffset ExpiresAt { get; }
    public DateTimeOffset? RevokedAt { get; private set; }

    public bool IsRevoked => RevokedAt is not null;

    private RefreshToken() { }

    private RefreshToken(string hash,
        UserId accountId,
        Guid familyId,
        DateTimeOffset now,
        TimeSpan lifetime)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(hash);

        if (hash.Length != HashLength)
            throw new ArgumentException($"Hash must have {HashLength} characters.", nameof(hash));

        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(lifetime, TimeSpan.Zero);


        Hash = hash;
        AccountId = accountId;
        FamilyId = familyId;
        ExpiresAt = now + lifetime;
    }

    public static RefreshToken Issue(string hash,
        UserId accountId,
        DateTimeOffset now,
        TimeSpan lifetime)
    {
        return new RefreshToken(hash, accountId, Guid.NewGuid(), now, lifetime);
    }

    public Result<RefreshToken> Rotate(string newHash, DateTimeOffset now, TimeSpan lifetime)
    {
        if (IsRevoked)
            return Result<RefreshToken>.Failure(AuthenticationErrors.RefreshToken.AlreadyRevoked);

        if (IsExpired(now))
            return Result<RefreshToken>.Failure(AuthenticationErrors.RefreshToken.Expired);

        RevokedAt = now;

        return Result<RefreshToken>.Success(new RefreshToken(newHash, AccountId, FamilyId, now, lifetime));
    }

    public Result Revoke(DateTimeOffset now)
    {
        if (IsRevoked)
            return Result.Failure(AuthenticationErrors.RefreshToken.AlreadyRevoked);

        RevokedAt = now;
        return Result.Success();
    }

    public bool IsActive(DateTimeOffset now) => !IsRevoked && !IsExpired(now);

    private bool IsExpired(DateTimeOffset now) => now >= ExpiresAt;
}
