# 26.  Structure the Angular app as lazy features with signals

Date: 2026-12-12

## Status

Accepted

## Context

The frontend had only the authentication pages, placed in `src/app/auth` next to the shared header and loaded eagerly from `app.routes.ts`. The root component also imported `LoginPage` without using it in its template, so every page ended up in the main bundle. Components used the default change detection.

That was enough for two pages, but the app is about to grow. Ticket 031 adds the first services, interceptors and a route guard, and later phases add the actions, friends, feed and profile screens. Without a written rule, each new file would land wherever it fits that day, features would start importing each other's pages and services, and the main bundle would grow with every screen, even for users who never open it.

On the backend, ADR 0002 and ADR 0004 already divide the system into modules with clear boundaries. The frontend had no equivalent.

## Alternatives Considered

- **Folders by file type** (`components/`, `services/`, `models/` at the root). Common in tutorials, but one feature spreads across every folder, the boundary between features is not visible, and no tool can check it. Rejected.
- **A library per feature in an Nx workspace**, with module boundary rules. The strongest isolation, but it adds a monorepo tool and a build layer for a single application. Rejected; reevaluate if the frontend is split into several applications.
- **Eager routes** (`children` in `app.routes.ts`). Simpler, but every feature is compiled into the main bundle. Rejected.
- **`loadComponent` for every page.** Produces the smallest chunks, but small pages of the same feature would be fetched in separate requests, and every route repeats an `import().then()`. Rejected as the default; kept for heavy pages (see Decision).
- **A global store now (NgRx).** Today the state is local to each page, and the only state that more than one feature will read soon is the logged-in session. A store would add
actions, reducers and effects without a problem to solve. Postponed to ADR 0028.
- **Default change detection.** Angular checks the whole component tree on every event, and nothing in the code says when a view must update. Rejected.

## Decision

### Folders

`src/app` is divided into three folders:

- **`core/`** holds the singletons of the application: services provided in root, HTTP interceptors and route guards. They are created once and live as long as the app. The
first ones arrive with ticket 031 (`AuthService`, the token and error interceptors and the route guard).
- **`shared/`** holds reusable presentational pieces: components, directives and pipes that only receive inputs and emit outputs. They do not inject services from `core/`,
call the API or know any feature. The header is the first one.
- **`features/`** holds one folder per feature (`features/auth`, and later `actions`, `friends`, `feed`, `profile`). A feature owns its routes, pages, feature-only
components and feature-only services. Pages fetch data and orchestrate; the components below them display.

When something is needed by a second feature, it leaves the feature: a presentational piece moves to `shared/`, a stateful singleton moves to `core/`.

### Dependency direction

- A feature may import from `core/` and `shared/`, never from another feature. Features reach each other only through the router, by URL.
- `core/` and `shared/` never import from `features/`.
- Only the root (`app.routes.ts`, `app.config.ts`) knows every feature, the same role the WebApp plays as composition root on the backend.

An ESLint rule fails the lint when a file in one feature imports from another feature. It is a local rule, `actionin/no-cross-feature-imports` in `eslint-rules/no-cross-feature-imports.js`, that resolves each relative import, export-from and dynamic `import()` and compares the first folder under `features/` on both sides. It checks only relative paths, because the project has no path aliases; adding aliases requires teaching the rule to resolve them. The other directions are checked in code review.

### Lazy loading

- Each feature is loaded on demand with `loadChildren` in `app.routes.ts`, pointing to the feature's routes file (`features/auth/auth.routes.ts`). That file is the only entry
point of a feature for the rest of the app.
- Inside a feature, routes reference their pages with `component`. The whole feature is already a separate chunk, so splitting it further is not needed by default.
- `loadComponent` is used only for a page that is heavy and rarely visited, so it gets its own chunk inside the feature.
- No file outside a feature imports one of its pages statically; doing so pulls the page back into the main bundle.

### Change detection and state

- Every component declares `ChangeDetectionStrategy.OnPush`.
- Local component state uses `signal` and `computed`. A view reading a signal is updated when that signal changes, so `OnPush` does not miss updates.
- State shared by more than one feature, such as the logged-in session, lives in a service in `core/` that exposes it as read-only signals.

A global store is adopted only when that is no longer enough. The trigger is recorded in ADR 0028: the same event, coming from HTTP or from a WebSocket, must change several
screens at once (a friend request that updates the header, the friends list and the feed).

## Consequences

Positive:

- Every new file has a defined place, and the folders show the features of the product.
- Features stay independent, as the backend modules do, and the lint catches an import between them before review.
- The main bundle does not grow with each feature: a user downloads a feature only when navigating to it.
- With `OnPush` and signals, the code states what changes a view, and Angular checks only the components affected.

Negative:

- The empty path redirects to `/auth`, so the first visit fetches the `auth` chunk right away. For now lazy loading adds one request and saves nothing; the gain appears as the
next features follow the same pattern.
- Reusing something from another feature takes an extra step: it must be moved to `shared/` or `core/` first. This friction is intended, but it costs time.
- With `OnPush`, changing a plain field or mutating an object does not update the view. State must go through signals or new input references, which is a common source of
bugs while the team gets used to it.
- The lint covers only imports between features. The rules for `core/` and `shared/` depend on code review.
- Services in `core/` with signals may grow into an informal store as more state becomes shared. ADR 0028 is the way out.

## References

- ADR 0002, ADR 0004, ADR 0028 (planned)
- https://angular.dev/style-guide
- https://angular.dev/guide/routing/define-routes#lazily-loaded-components-and-routes
- https://angular.dev/guide/signals
- https://angular.dev/best-practices/skipping-subtrees
