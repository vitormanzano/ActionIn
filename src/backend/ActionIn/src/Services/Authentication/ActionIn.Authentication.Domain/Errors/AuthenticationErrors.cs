using ActionIn.Core.Results;

namespace ActionIn.Authentication.Domain.Errors;

public static class AuthenticationErrors
{
    public static class Email
    {
        public static readonly Error Empty =
            Error.Validation("Email.Empty", "Email is required.");

        public static readonly Error InvalidFormat =
            Error.Validation("Email.InvalidFormat", "Email format is invalid.");

        public static readonly Error TooLong =
            Error.Validation("Email.TooLong", "Email is too long.");

        public static readonly Error AlreadyInUse =
            Error.Conflict("Email.AlreadyInUse", "Email already in use.");

    }

    public static class Username
    {
        public static readonly Error Empty =
            Error.Validation("Username.Empty", "Username is required.");

        public static readonly Error InvalidCharacter =
            Error.Validation("Username.InvalidCharacters", "Username can only contain letters without accents, numbers, '.', '_' and '-'.");

        public static readonly Error TooShort =
            Error.Validation("Username.TooShort", "Username must have at least 4 characters.");

        public static readonly Error TooLong =
            Error.Validation("Username.TooLong", "Username is too long.");

        public static readonly Error AlreadyInUse =
            Error.Conflict("Username.AlreadyInUse", "Username already in use.");
    }

    public static class Password
    {
        public static readonly Error Empty =
        Error.Validation("Password.Empty", "Password is required.");

        public static readonly Error TooShort =
            Error.Validation("Password.TooShort", "Password must have at least 4 characters.");

        public static readonly Error TooLong =
            Error.Validation("Password.TooLong", "Password is too long.");

        public static readonly Error CurrentIncorrect =
            Error.Validation("Password.CurrentIncorrect", "Current password is incorrect.");
    }

    public static class Account
    {
        public static Error InvalidData(IEnumerable<FieldError> fieldErrors) =>
            Error.Validation("Account.InvalidData", "Account data is invalid.", fieldErrors);

        public static readonly Error InvalidCredentials =
            Error.Unauthorized("Account.InvalidCredentials", "Invalid credentials.");

        public static readonly Error EmptyUsernameOrPassword =
            Error.Validation("Account.EmptyUsernameOrPassword", "Provide a username or a password.");

        public static readonly Error NotFound =
            Error.NotFound("Account.NotFound", "Account not found");
    }

    public static class RefreshToken
    {
        public static readonly Error AlreadyRevoked =
            Error.Unauthorized("RefreshToken.AlreadyRevoked", "Refresh token was already revoked.");

        public static readonly Error Expired =
            Error.Unauthorized("RefreshToken.Expired", "Refresh token has expired.");

        public static readonly Error Empty =
            Error.Validation("RefreshToken.Empty", "Refresh token is required.");

        public static readonly Error NotFound =
            Error.Unauthorized("RefreshToken.NotFound", "Refresh token was not found.");

        public static readonly Error Missing =
            Error.Unauthorized("RefreshToken.Missing", "Refresh token was not provided.");
    }
}


