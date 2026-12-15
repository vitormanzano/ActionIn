// Mirrors the value objects in
// src/backend/ActionIn/src/Services/Authentication/ActionIn.Authentication.Domain/ValueObjects
// A change on one side must be made in other.
export const AccountRules = {
  username: {
    minLength: 4, // Username.MinLength
    maxLength: 30, // Username.MaxLength
    allowedCharacters: /^[a-zA-Z0-9._-]+$/, // Username.AllowedCharacters
  },
  email: {
    maxLength: 254, // Email.MaxLength
  },
  password: {
    minLength: 4, // Password.MinLength
    maxLength: 128, // Password.MaxLength
  },
} as const;
