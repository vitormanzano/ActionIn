using ActionIn.Authentication.Domain.Aggregates;

namespace ActionIn.Authentication.Application.Token;

public sealed record RefreshTokenSecret
{
    public string Token { get; }
    public string Hash { get; }

    private RefreshTokenSecret(string token, string hash)
    {
        Token = token;
        Hash = hash;
    }

    public static RefreshTokenSecret Create(string token, string hash)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(token);
        ArgumentException.ThrowIfNullOrWhiteSpace(hash);

        if (hash.Length != RefreshToken.HashLength)
            throw new ArgumentException($"Hash must have {RefreshToken.HashLength} characters.", nameof(hash));

        return new(token, hash);
    }

    public override string ToString() => "RefreshTokenSecret Token = [redacted]";
}


