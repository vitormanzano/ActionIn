namespace ActionIn.Authentication.Application.Token;

public sealed record AccessToken
{
    public string Value { get; }
    public DateTimeOffset ExpiresAt { get; }

    public static AccessToken Create(string value, DateTimeOffset expiresAt)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("Access token value cannot be empty.", nameof(value));

        if (expiresAt == default)
            throw new ArgumentException("Expiration must be set.", nameof(expiresAt));


        return new(value, expiresAt.ToUniversalTime());
    }

    private AccessToken(string value, DateTimeOffset expiresAt)
    {
        Value = value;
        ExpiresAt = expiresAt;
    }

    public override string ToString() => $"Access token expires at: {ExpiresAt:O}";
}
