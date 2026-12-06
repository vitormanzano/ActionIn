# ActionIn

[![CI](https://github.com/vitormanzano/ActionIn/actions/workflows/ci.yml/badge.svg)](https://github.com/vitormanzano/ActionIn/actions/workflows/ci.yml)
![.NET](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet)
![Angular](https://img.shields.io/badge/Angular-22-DD0031?logo=angular)
![PostgreSQL](https://img.shields.io/badge/PostgreSQL-18-4169E1?logo=postgresql&logoColor=white)

**ActionIn** is a social network for sharing what you are doing in real time. Start an *action* — studying, running, coding — and your friends see what you are doing and how long you have been at it. And vice versa.

The project is also a study in software architecture: a **modular monolith** built with **Domain-Driven Design**, **CQRS-style commands** and every relevant decision recorded as an **Architecture Decision Record**.

---

## Table of contents

- [Project status](#project-status)
- [Architecture](#architecture)
- [Tech stack](#tech-stack)
- [Getting started](#getting-started)
- [Running the tests](#running-the-tests)
- [Repository structure](#repository-structure)
- [Documentation](#documentation)
- [Contributing](#contributing)

---

## Project status

> 🚧 **Work in progress.** The Authentication module is the first one being built; the other modules are planned.

| Module | Requirement | Status |
|---|---|---|
| Authentication | [FR01 – Register account](docs/functionalRequirements/Account/FR01-register-account.md) | ✅ Done |
| Authentication | [FR02 – Login](docs/functionalRequirements/Account/FR02-login.md) | 🕓 Planned |
| Authentication | [FR03 – Edit account](docs/functionalRequirements/Account/FR03-edit-account.md) | 🕓 Planned |
| Authentication | [FR04 – Delete account](docs/functionalRequirements/Account/FR04-delete-account.md) | 🕓 Planned |
| Action | [FR05 – Start action](docs/functionalRequirements/Action/FR05-start-action.md) | 🕓 Planned |
| Action | [FR06 – Finish action](docs/functionalRequirements/Action/FR06-finish-action.md) | 🕓 Planned |
| Action | [FR09 – View action details](docs/functionalRequirements/Action/FR09-view-action-details.md) | 🕓 Planned |
| Profile | [FR07 – See my actions](docs/functionalRequirements/Profile/FR07-see-my-actions.md) | 🕓 Planned |
| Profile | [FR08 – Time spent on my actions](docs/functionalRequirements/Profile/FR08-see-how-much-time-i-have-spent-on-my-actions.md) | 🕓 Planned |
| Friends | [FR10 – View friend's profile](docs/functionalRequirements/Friends/FR10-view-friends-profile.md) | 🕓 Planned |
| Friends | [FR11 – View friends' actions](docs/functionalRequirements/Friends/FR11-view-friends-actions.md) | 🕓 Planned |


---

## Architecture

ActionIn is a **modular monolith** ([ADR 0002](docs/architecture-decision-log/0002-modular-monolith-system-architecture.md)): one deployable application, split into modules that map 1:1 to the bounded contexts of the domain ([ADR 0004](docs/architecture-decision-log/0004-divide-the-system-into-4-modules.md)).

| Module | Subdomain type | Responsibility |
|---|---|---|
| **Action** | Core | Start, finish and track actions |
| **Friends** | Core | Friendships and the friends' feed |
| **Profile** | Supporting | A user's history and time statistics |
| **Authentication** | Generic | Accounts, credentials and login |

A single REST host exposes every module ([ADR 0005](docs/architecture-decision-log/0005-create-one-rest-api-module.md)), and a shared kernel (`ActionIn.Core`) provides the DDD and messaging building blocks.

```mermaid
flowchart TB
    Client[Angular SPA] --> WebApp[ActionIn.WebApp<br/>REST API + composition root]

    subgraph Auth[Authentication module]
        App[Application<br/>commands, handlers, DTOs]
        Domain[Domain<br/>aggregates, value objects, events]
        Data[Data<br/>EF Core, repositories, migrations]
        ACL[AntiCorruption<br/>MailKit email sender]
    end

    WebApp --> App
    App --> Domain
    Data --> Domain
    ACL --> Domain
    Data --> DB[(PostgreSQL)]
    ACL --> SMTP[SMTP server]

    Core[ActionIn.Core<br/>shared kernel] -.-> Auth
```

### Layers inside a module

Each module follows the same layout ([ADR 0009](docs/architecture-decision-log/0009-define-layer-responsibilities.md)):

- **Domain** — aggregates, value objects, domain services and domain events. It does not depend on any other layer.
- **Application** — use cases expressed as commands and handlers dispatched through MediatR.
- **Data** — persistence with EF Core + Npgsql, following the module persistence conventions ([ADR 0013](docs/architecture-decision-log/0013-define-persistence-conventions-for-modules.md)).
- **AntiCorruption** — adapters to external services, keeping them out of the domain.

These rules are not just conventions: they are **enforced by architecture tests** written with NetArchTest.

### Example: registering an account

```mermaid
sequenceDiagram
    participant C as AuthenticationController
    participant M as MediatR
    participant H as RegisterAccountCommandHandler
    participant D as Domain (AuthenticationService / Account)
    participant R as Repository / UnitOfWork
    participant I as PublishDomainEventInterceptor
    participant E as NewAccountRegistered handler

    C->>M: SendCommand(RegisterAccountCommand)
    M->>H: Handle
    H->>D: RegisterAsync
    D->>D: Account.Register: validate, hash password
    D->>D: AddDomainEvent(NewAccountRegisteredEvent)
    D->>D: verify username/email uniqueness
    D-->>H: Account
    H->>R: Register + Commit
    R->>I: SavedChangesAsync (account persisted)
    I->>I: collect and clear domain events of tracked aggregates
    I->>M: PublishEvent(NewAccountRegisteredEvent)
    M->>E: Handle
    E-->>E: send welcome email
```

### Key decisions

| ADR | Decision |
|---|---|
| [0002](docs/architecture-decision-log/0002-modular-monolith-system-architecture.md) | Use a modular monolith |
| [0004](docs/architecture-decision-log/0004-divide-the-system-into-4-modules.md) | Divide the system into 4 modules |
| [0007](docs/architecture-decision-log/0007-use-result-pattern.md) | Use the Result pattern |
| [0008](docs/architecture-decision-log/0008-raise-domain-events-from-aggregates.md) | Raise domain events from aggregates and dispatch them on commit |
| [0010](docs/architecture-decision-log/0010-keep-mediatr-under-the-community-license.md) | Keep MediatR under the Community license |
| [0011](docs/architecture-decision-log/0011-split-authenticationservice-into-focused-domain-behavior.md) | Split `AuthenticationService` into focused domain behavior |

See the [full decision log](docs/architecture-decision-log/) and the [bounded contexts](docs/domain/bounded-contexts.md) / [context map](docs/domain/context-map.md).

---

## Tech stack

| Area | Technologies |
|---|---|
| Backend | .NET 10, ASP.NET Core, MediatR, FluentValidation |
| Persistence | Entity Framework Core, Npgsql, PostgreSQL 18 |
| Email | MailKit |
| Frontend | Angular 22, TypeScript, RxJS |
| Tests | xUnit, NetArchTest, Testcontainers, Vitest |
| Tooling | Docker Compose, GitHub Actions, central NuGet package management |

---

## Getting started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Node.js](https://nodejs.org/) and npm
- [Docker](https://www.docker.com/)
- EF Core CLI (optional, for migrations): `dotnet tool install --global dotnet-ef`

### 1. Install the git hooks

From the repository root:

```bash
npm install
```

This installs the repository tooling from the root `package.json` (Husky, commitlint, lint-staged) and, through its `prepare` script, points git at the hooks in `.husky/`. Run it once after cloning. The `npm install` inside `src/frontend/ActionIn` installs only the frontend dependencies and does not install the hooks.

To check that the hooks are active:

```bash
git config core.hooksPath   # prints .husky/_
```

### 2. Start the database

From the repository root:

```bash
docker compose up -d
```

This starts PostgreSQL on `localhost:5432` (user `postgres`, password `postgres`, database `ActionIn`).

### 3. Configure the backend

Secrets are not stored in `appsettings.json`. Set them with user-secrets:

```bash
cd src/backend/ActionIn
dotnet user-secrets --project src/WebApp/ActionIn.WebApp set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=ActionIn;Username=postgres;Password=postgres"
dotnet user-secrets --project src/WebApp/ActionIn.WebApp set "Smtp:Password" "<your-smtp-password>"
```

Or use environment variables: `ConnectionStrings__DefaultConnection` and `Smtp__Password`.

> Without an SMTP username and password, the email sender skips authentication.

### 4. Run the backend

```bash
cd src/backend/ActionIn
dotnet run --project src/WebApp/ActionIn.WebApp
```

The API listens on `http://localhost:5199` and `https://localhost:7271`. Sample requests are in [`ActionIn.WebApp.http`](src/backend/ActionIn/src/WebApp/ActionIn.WebApp/ActionIn.WebApp.http).

### 5. Run the frontend

```bash
cd src/frontend/ActionIn
npm install
npm start
```

Open `http://localhost:4200`.

---

## Running the tests

```bash
# Backend (unit, architecture and integration tests)
cd src/backend/ActionIn
dotnet test ActionIn.slnx

# Frontend
cd src/frontend/ActionIn
npm test
```

| Test project | What it covers |
|---|---|
| `ActionIn.Core.Tests` | Shared kernel building blocks |
| `ActionIn.Authentication.Tests` | Value objects, the `Account` aggregate, password hashing and **layer rules** (architecture tests) |
| `ActionIn.IntegrationTests` | The API end to end against a real PostgreSQL container (Testcontainers) — requires Docker |

---

## Repository structure

```
ActionIn/
├── .husky/                      # Git hooks (commit-msg, pre-commit)
├── package.json                 # Repository tooling only: Husky, commitlint, lint-staged
├── docker-compose.yml           # PostgreSQL for local development
├── docs/
│   ├── architecture-decision-log/   # ADRs
│   ├── domain/                      # Bounded contexts and context map
│   ├── functionalRequirements/      # FR01–FR11
│   ├── formatting/                  # Git and ticket conventions
│   └── roadmap/                     # Execution plan by phase
└── src/
    ├── backend/ActionIn/
    │   ├── src/
    │   │   ├── Services/
    │   │   │   ├── Core/                # Shared kernel
    │   │   │   └── Authentication/      # Domain, Application, Data, AntiCorruption
    │   │   └── WebApp/                  # REST API host
    │   └── tests/
    └── frontend/ActionIn/           # Angular SPA
```

---

## Documentation

- 📐 [Architecture Decision Records](docs/architecture-decision-log/)
- 🧭 [Bounded contexts](docs/domain/bounded-contexts.md) and [context map](docs/domain/context-map.md)
- 📋 [Functional requirements](docs/functionalRequirements/)
- 🔀 [Branching](docs/formatting/git/branching.md) and [commit message](docs/formatting/git/commit-message.md) conventions

---

## Contributing

1. Create a branch from `main` named `feature/<ticketId>` or `bugfix/<ticketId>`.
2. Write commits as `prefix: subject` (`feat:`, `fix:`, `refactor:`, `docs:`…), followed by the motivation and what the commit does.
3. Record any architectural decision as a new ADR in the same pull request.
4. Open a pull request using the [template](.github/pull_request_template.md); it is merged into `main` with `--no-ff`.
