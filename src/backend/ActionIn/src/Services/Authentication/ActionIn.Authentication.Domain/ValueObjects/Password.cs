using ActionIn.Authentication.Domain.Errors;
using ActionIn.Authentication.Domain.Hasher;
using ActionIn.Core.Results;

namespace ActionIn.Authentication.Domain.ValueObjects;

public sealed record Password
{
    public const int MinLength = 4;

    /// <summary>
    /// Maximum length of the plain-text password. Rejects oversized input before
    /// it reaches the hasher (PBKDF2, 100k iterations), so a single request cannot
    /// burn CPU. Not related to the stored hash or the database column.
    /// </summary>
    public const int MaxLength = 128;

    /// <summary>
    ///  Maximum length of the stored hash (database column). The current
    /// PasswordHasher produces 97 characters: 64 hex hash + '-' + 32 hex salt.
    /// </summary>
    public const int HashMaxLength = 128;
    public string Hash { get; private init; } = string.Empty;

    private Password() { }

    private Password(string hash)
    {
        Hash = hash;
    }

    public static Result<Password> Create(string? password, IPasswordHasher hasher)
    {
        string plainText = password ?? string.Empty;

        Result validation = Validate(plainText);
        if (validation.IsFailure)
            return Result<Password>.Failure(validation.Error);

        string hashed = hasher.Hash(plainText);
        return Result<Password>.Success(new Password(hashed));
    }

    public static Password FromHash(string hash) => new(hash);

    public Result Verify(string? password, IPasswordHasher hasher)
    {
        string plainText = password ?? string.Empty;

        if (plainText.Length is 0 or > MaxLength)
            return Result.Failure(AuthenticationErrors.Account.InvalidCredentials);

        bool isEqual = hasher.Verify(plainText, Hash);

        if (!isEqual)
            return Result.Failure(AuthenticationErrors.Account.InvalidCredentials);

        return Result.Success();
    }

    private static Result Validate(string password)
    {
        if (password.Length == 0)
            return Result.Failure(AuthenticationErrors.Password.Empty);

        if (password.Length < MinLength)
            return Result.Failure(AuthenticationErrors.Password.TooShort);

        if (password.Length > MaxLength)
            return Result.Failure(AuthenticationErrors.Password.TooLong);

        return Result.Success();
    }

    public override string ToString()
    {
        return "Password:  *** ";
    }
}

