# 13.  Define persistence conventions for modules

Date: 2026-12-01

## Status

Accepted

## Context

ADR 0004 divides the system into modules and lists, as a consequence, that "in addition to the application, we must divide the data". Until now nothing in the database showed
that division: the Authentication tables lived in the default `public` schema, next to EF Core's `__EFMigrationsHistory`. A second module would have shared the same namespace
and the same migrations history.

The names came from EF Core defaults (`"Accounts"`, `"Id"`, `"IX_Accounts_email"`). PostgreSQL folds unquoted identifiers to lower case, so PascalCase names must be quoted in
every hand-written query, and a typo in casing silently points to another object.

The value objects `Username`, `Email` and `Password` were mapped as owned types. Each one holds a single value, but an owned type models an embedded entity, which is more
machinery than the concept needs. Their column lengths had already been sized from the domain rules (the global `varchar(100)` convention was removed), but there was no
written rule saying every string column must have a justified length.

The Action, Profile and Friends modules will each get a DbContext. Without a recorded convention, each one would make these choices again.

## Alternatives Considered

- **One database per module.** Strongest isolation, but it removes transactions and queries across modules inside the monolith and multiplies connection strings, migrations
runs and backups. Too much for a modular monolith that runs as one process (ADR 0002). Kept as the path when a module is extracted as a service (ADR 0006).
- **Keep `public` and prefix table names per module** (`auth_accounts`). No separation of permissions or migrations history, and the boundary depends on discipline only.
Rejected.
- **`EFCore.NamingConventions` (`UseSnakeCaseNamingConvention`).** Converts every name automatically, but adds a dependency and hides the final names, while index names are
already shared as constants with the unique-violation handling in `Commit`. Rejected for now; reevaluate if explicit names become repetitive across modules.
- **Keep value objects as owned types.** Works, and allows querying a member (`a.Email.Address`). Rejected because single-value objects are better expressed as a value mapped
to one column.

## Decision

- **One schema per module**, named after the module in lower case (`authentication`). It is set with `HasDefaultSchema` from a public constant on the module's DbContext
(`AuthenticationContext.Schema`).
- **The migrations history lives in the module's schema**, configured with `MigrationsHistoryTable("__EFMigrationsHistory", <Context>.Schema)` where the DbContext is
registered.
- **Names are snake_case:** tables in plural (`accounts`), columns (`id`, `username`), indexes as `ix_<table>_<column>`. Names are set explicitly in the mapping. The primary 
key constraint keeps EF Core's default name (`PK_<table>`).
- **Single-value value objects are mapped with value converters** (`HasConversion`), and their indexes are declared on the converted property.
- **Value objects rebuilt from the database use a dedicated factory** that does not validate or transform the value (`Username.Rehydrate`, `Email.Rehydrate`,
`Password.FromHash`). `Create` stays the only entry point for external input.
- **Queries compare the whole value object** (`a.Email == email`). EF Core cannot translate member access on a converted property (`a.Email.Address`), so repositories receive
value objects, not strings.
- **Every string column has an explicit maximum length taken from a domain constant** and justified next to it: `Username.MaxLength` (30), `Email.MaxLength` (254, the maximum
length of an address in RFC 5321), `Password.HashMaxLength` (128, for the 97-character hash produced by `PasswordHasher`).

## Consequences

Positive:

- The module boundary is visible in the database. Each module's tables and migrations history can be listed, granted, or moved as a unit, which also prepares an extraction
(ADR 0006).
- Names need no quoting in SQL, and the unique index names used by `Commit` are defined once.
- The mapping states the size and purpose of every column.

Negative:

- **Moving the migrations history does not move the existing rows.** A database created before this decision does not find its history in the new schema and tries to run
`InitialCreate` again. Local databases must be recreated, and any shared database needs the history table moved by hand before updating.
- Explicit names must be remembered for every new property and index.
- Rehydration factories are public, because the Data project is another assembly. Any code could use them to skip validation; their names make the intent explicit and code
review enforces it.
- Value objects with converters cannot be filtered by their members in LINQ. Queries that need, for example, a `LIKE` on part of the value will require a different mapping or
a raw query.

## References

- ADR 0002, ADR 0004, ADR 0006
- https://www.postgresql.org/docs/current/ddl-schemas.html
- https://learn.microsoft.com/ef/core/modeling/value-conversions
- https://learn.microsoft.com/ef/core/managing-schemas/migrations/history-table
- https://www.rfc-editor.org/rfc/rfc5321#section-4.5.3.1
