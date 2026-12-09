# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.
Never gives me the answer until i ask

## Repository layout

Monorepo; this file lives at the git root. Paths below are relative to it unless a section says otherwise.

- `src/backend/ActionIn/` — .NET 10 backend (solution `ActionIn.slnx`).
- `src/frontend/ActionIn/` — Angular 22 frontend (`npm start`, `npm run build`, `npm test`), only auth pages so far.
- `docker-compose.yml` (repo root) — only Postgres (`postgres`/`postgres`, db `ActionIn`, port 5432).
- `docs/` — ADRs, functional requirements (FR01–FR11), git conventions, `httpRequests.txt` (xh examples).

ActionIn is a social network where users start an "action" and friends see what they're doing and for how long. Only the Authentication module (FR01 register account) is implemented.

## Roadmap (always follow it)

All work follows the roadmap in `docs/roadmap/`. It is gitignored (local only), so read it from disk; `docs/ROADMAP_PROMPT.md` is the prompt it was generated from.

- `docs/roadmap/README.md` — how to use it, the 11 engineering pillars, proposed ADRs, refactoring backlog, design-pattern catalog, "what not to use", ticket conventions.
- `docs/roadmap/execution-order.md` — ticket order; the next ticket is the next number. `phase-<n>-*.md` holds each phase's tasks, acceptance criteria and tickets.
- `docs/roadmap/learning-guide.md` — how each ticket is studied (prediction first, study skills, PR as decision log).

When working on or discussing a task:

- Find its ticket in the roadmap and stay inside its scope and acceptance criteria. If a request is outside the roadmap or out of order, say so before acting.
- Apply best practices for the stack (.NET, EF Core, DDD, Angular, testing, security) together with the roadmap's own rules: write the ADR in the PR that makes the decision, respect the "what not to use" table, and apply the scout rule (small cleanup in a separate `refactor:` commit; big ones become tickets).
- If something in the code or in a request contradicts a best practice or the roadmap, point it out and explain why instead of silently following it.
- One ticket = one branch = one PR. The `- [ ]` of a task is checked only when its PR is merged into `main`.

## Backend commands

`docker compose up -d` from the root starts Postgres. The other commands run from `src/backend/ActionIn`, and the paths in the rest of this section are relative to that folder:

```bash
cd src/backend/ActionIn
dotnet build ActionIn.slnx
dotnet run --project src/WebApp/ActionIn.WebApp       # http://localhost:5199, https://localhost:7271
dotnet test ActionIn.slnx
dotnet test tests/ActionIn.Authentication.Tests --filter "FullyQualifiedName~AccountTests"   # single class/test
```

Requests can be tried with `src/WebApp/ActionIn.WebApp/ActionIn.WebApp.http`. EF migrations live in `ActionIn.Authentication.Data`:
`dotnet ef migrations add <Name> -p src/Services/Authentication/ActionIn.Authentication.Data -s src/WebApp/ActionIn.WebApp`.

Configuration: `ConnectionStrings:DefaultConnection` is empty in `appsettings.json` and `Smtp:Password` is not set — supply both via user-secrets/env vars (`ConnectionStrings__DefaultConnection`, `Smtp__Password`). Without SMTP username+password the sender skips authentication.

NuGet versions are managed centrally in `Directory.Packages.props` (`ManagePackageVersionsCentrally`), so `PackageReference`s in csproj files carry no version.

## Architecture

Paths in this section and in Gotchas are relative to `src/backend/ActionIn`.

Modular monolith (ADR 0002/0004) using DDD + CQRS-style commands over MediatR. Per-module projects under `src/Services/<Module>/`, plus a shared kernel and a single REST host (ADR 0005):

- `ActionIn.Core` — shared kernel: `Entity`, `AggregateRoot` (holds `DomainEvents`; `AddDomainEvent` / `ClearDomainEvents`), `IRepository`/`IUnitOfWork`, `Message`/`Command`/`Event`, `ICommandHandler<T>`, `IQuery*`.
- `ActionIn.Core.Infrastructure` — `IMediatrHandler` (thin wrapper over `IMediator` exposing `SendCommand` / `PublishEvent`), MediatR pipeline behaviors (logging, validation) and `PublishDomainEventInterceptor` (EF Core `SaveChangesInterceptor`).
- `ActionIn.Authentication.Domain` — aggregate `Account`, value objects (`Email`, `Password`, `Username`), `AuthenticationService`, `IPasswordHasher`, repository and `IEmailSender` interfaces, and domain events + handlers (`NewAccountRegistered` sends the welcome email).
- `ActionIn.Authentication.Application` — commands/handlers (`RegisterAccountCommandHandler`), DTOs, mappers.
- `ActionIn.Authentication.Data` — EF Core/Npgsql `AuthenticationContext`, mappings, migrations, repository implementation.
- `ActionIn.Authentication.AntiCorruption` — MailKit `EmailSender` behind `IEmailSender` (keeps SMTP out of the domain).
- `ActionIn.WebApp` — controllers + composition root.

Request flow for register: `AuthenticationController` → `IMediatrHandler.SendCommand(RegisterAccountCommand)` → `RegisterAccountCommandHandler` → `AuthenticationService.RegisterAsync` → `Account.Register` (validation/hashing, then `AddDomainEvent(NewAccountRegisteredEvent)` on the aggregate) → uniqueness check → repository + `UnitOfWork.Commit()` → `PublishDomainEventInterceptor.SavedChangesAsync` (runs only after the save succeeds) collects and clears the events of tracked aggregates and calls `PublishEvent` → event handler sends the welcome email.

Domain events (ADR 0008): aggregates raise events with `AddDomainEvent`; command handlers never publish them. Dispatch happens on commit through the interceptor, which is registered in `AddDbInterceptor()` and attached in each module's `DbContext.OnConfiguring` (`optionsBuilder.AddInterceptors(interceptor)`) — a new module's context must do the same.

### Gotchas

- **DI registration is manual** in `WebApp/Extensions/ServiceExtensions.cs`. Each new command handler must be added to `AddCustomCommands()` (`ICommandHandler<T>` → implementation) in addition to MediatR assembly scanning in `Mediator()`; new services/repositories go in `AddCustomServices()`. A new module's assemblies must also be added to the MediatR scan.
- Layer rules are enforced by NetArchTest in `tests/ActionIn.Authentication.Tests/ArchTests/Modules/LayerTests.cs`: Domain must not reference Application/Data; Application must not reference Data; Data must reference Domain. Keep new code consistent with this.
- Tests use xUnit; unit tests are under `UnitTests/` (value objects, `Account`, hasher), `ActionIn.Core.Tests` covers the shared kernel.

## Conventions (from `docs/formatting`)

- Branches: `feature/<ticketId>`, `bugfix/<ticketId>`; merged to `main` with `--no-ff`.
- Commit messages: `prefix: subject line`, then a blank line, the motivation, and what the commit does (prefixes in history: `feat:`, `docs:`).
- Per project memory: when asked to "escrever commits", only propose messages — never run `git commit`.
