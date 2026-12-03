# 11.  Split AuthenticationService into focused domain behavior

Date: 2026-12-03

## Status

Accepted

Amends ADR 0006.

## Context

ADR 0006 moved `AuthenticationService` from the Application to the Domain, because it held business rules. The rules stayed in the right layer, but in a single class that did three unrelated things:

- **Registration:** create the account through `Account.Register`.
- **Uniqueness:** reject an e-mail or username that another account already uses.
- **Login:** load the account by e-mail and check the password.

A change to login and a change to registration touched the same class, and every test of one needed the dependencies of the other.

Two of those jobs were also done in the wrong way:

- To know whether an e-mail or username was taken, the service loaded the whole account (`GetByEmailAsync`, `GetByUsernameAsync`) and compared it to `null`. EF Core read the row, built the aggregate and its value objects, only to answer yes or no.
- To verify a password, the service read `account.Password.Hash` and called `IPasswordHasher.Verify` itself. The stored hash left the aggregate, and the decision about a password was taken outside the object that owns it.

Uniqueness is not an invariant of one `Account`: it is a rule over the set of all accounts. An aggregate only sees its own state, so it cannot enforce it alone; a domain service with access to the other accounts can.

## Alternatives Considered

- **Keep one `AuthenticationService`.** No new types, but the class keeps two reasons to change and grows with every authentication feature (refresh tokens, password change).
- **Move the rules to command handlers.** Would make handlers own business rules and undo ADR 0006. Rejected; handlers only orchestrate (ADR 0009).
- **Check uniqueness inside `Account.Register`, passing the repository in.** The aggregate would depend on persistence and would answer a question about other aggregates. Rejected.
- **A registration service that creates the account and checks uniqueness.** Closer to the old method, but it mixes the creation rules, already owned by `Account.Register`, with the uniqueness rule. Rejected in favor of a service that owns uniqueness only.
- **Let the uniqueness service depend on `IAuthenticationRepository`.** Works with no new interface, but gives the service methods it must not use (`Register`, `UnitOfWork`), so "uniqueness only" would depend on discipline. Rejected.
- **Rely only on the unique indexes.** The database already rejects duplicates and `Commit` translates the violation into a conflict (ADR 0013), but the rule would exist only in the database and every duplicate would cost a failed insert. Kept as the final guarantee, not as the only check.

## Decision

- **Password verification is behavior of the aggregate.** `Password.Verify(password, hasher)` compares the input with its own hash, and `Account.VerifyPassword(password, hasher)` delegates to it. Every failure returns `Account.InvalidCredentials`, so a caller cannot tell why it failed. Input that is empty or longer than `Password.MaxLength` is rejected before reaching the hasher, so a single request cannot spend a full PBKDF2 run on an oversized password.
- **Uniqueness is owned by a domain service that does nothing else.** `IAccountUniquenessPolicy` / `AccountUniquenessPolicy` exposes `VerifyUniquenessAsync(Account, CancellationToken)` and returns `Email.AlreadyInUse` or `Username.AlreadyInUse`, checking the e-mail first. It does not create, validate, hash, save or commit.
- **Existence checks go through a narrow port.** `IAccountUniquenessChecker`, in the Domain, exposes only `EmailExistsAsync` and `UsernameExistsAsync`. They receive value objects and return `bool`. `AuthenticationRepository` implements it with `AnyAsync`, which translates to `EXISTS` and loads no entity.
- **A checker answers facts; a policy applies the rule.** The port returns `bool` and knows nothing about errors. The policy decides that an existing e-mail is a conflict and chooses the error.
- **`AuthenticationService` keeps registration only.** `RegisterAsync` validates through `Account.Register` and then calls the policy, so invalid data is reported before any query runs. `LoginAsync` is removed; ticket 025 orchestrates login in a command handler that calls `Account.VerifyPassword`.

## Consequences

Positive:

- Registration and login change independently, and each piece is tested on its own: `Password.Verify`, `Account.VerifyPassword`, the policy with an in-memory checker, and `RegisterAsync` with the real policy over an in-memory repository.
- The stored hash no longer leaves the aggregate to be compared somewhere else.
- The uniqueness service cannot write: its only dependency has no method that saves.
- The existence query reads no row data and builds no aggregate.

Negative:

- More types for the same feature: a port, a policy and its interface.
- `AuthenticationRepository` is registered once per interface it implements, so the container creates two instances per request. Both share the scoped `AuthenticationContext` and the checker only reads, so this is harmless today.
- **The check and the insert are still not atomic.** Two concurrent registrations can both pass the policy; the unique indexes remain the real guarantee and the second request still ends in a conflict through `Commit`.
- Until ticket 025, the Domain has no login use case.

## References

- ADR 0006, ADR 0007, ADR 0009, ADR 0013
