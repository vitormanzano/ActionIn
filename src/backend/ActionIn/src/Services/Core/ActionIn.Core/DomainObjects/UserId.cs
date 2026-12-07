namespace ActionIn.Core.DomainObjects;

public readonly record struct UserId
{
    public Guid Value { get; }

    private UserId(Guid value)
    {
        Value = value;
    }

    public static UserId Create(Guid value)
    {
        if (value == Guid.Empty)
            throw new ArgumentException("A user id cannot be empty", nameof(value));

        return new UserId(value);
    }

    public static bool TryParse(string? value, out UserId userId)
    {
        if (Guid.TryParse(value, out var guid) && guid != Guid.Empty)
        {
            userId = new UserId(guid);
            return true;
        }

        userId = default;
        return false;
    }

    public override string ToString() => Value.ToString();
}


