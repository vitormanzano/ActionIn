# How the commit message should be formatted

Commit messages follow [Conventional Commits](https://www.conventionalcommits.org/en/v1.0.0/), plus
a required body. The rule is enforced by tools, not by memory: see [Enforcement](#enforcement).

## Structure

```
type(scope): Subject line

Motivation: why this commit exists, the problem it solves.

Description: what this commit does.
```

- **Header** (`type(scope): Subject line`): required, at most 100 characters.
- **Blank line** between the header and the body: required.
- **Body**: required. Write the motivation first, then what the commit does. Lines have at most 100
  characters.

Every commit must follow this structure. Merge commits are the only exception (see
[Merge commits](#merge-commits)).

## Type

The type is required and lowercase. Accepted types:

| Type | Use it for |
|---|---|
| `feat` | A new feature |
| `fix` | A bug fix |
| `refactor` | A code change that neither fixes a bug nor adds a feature |
| `perf` | A code change that improves performance |
| `test` | Adding or correcting tests |
| `docs` | Documentation only |
| `style` | Formatting or whitespace that does not change behavior |
| `build` | The build system or dependencies (csproj, `package.json`, NuGet, npm) |
| `ci` | The CI configuration (`.github/workflows/`) |
| `chore` | Repository maintenance that fits no other type (tooling, hooks, config) |
| `revert` | Reverting a previous commit |

## Scope

Optional. Name the module or area the commit touches, in lowercase, for example
`feat(authentication): ...` or `chore(repo): ...`.

## Subject

- Starts with a capital letter and uses the imperative mood: `Add login`, not `Added login` or
  `Adds login`.
- Does not end with a period.
- No leading space before the type.

## Examples

Accepted:

```
feat(authentication): Issue JWT access tokens on login

FR02 has a service method and no endpoint, so nothing is protected.

Adds the login endpoint, which returns a signed access token, and registers the JWT bearer scheme.
```

```
ci: Check commit messages on pull requests

The commit-msg hook can be skipped with --no-verify.

Adds a commitlint job that validates the commits of every pull request.
```

Rejected:

| Message | Why |
|---|---|
| `Add login` | No type |
| ` refactor: Extract service` | Leading space |
| `Feat: Add login` | Type is not lowercase |
| `feature: Add login` | `feature` is not an accepted type |
| `feat: Add login.` | Subject ends with a period |
| `feat: Add login` with no body | Body is required |
| Body right below the header | Missing blank line |

## Merge commits

Merge commits created by `git merge --no-ff`, `git pull` or the GitHub merge button keep their
default message (`Merge branch ...`, `Merge pull request ...`). commitlint ignores them, so they
need no type and no body. If you edit a merge message so it no longer starts with `Merge`, it is
validated like any other commit.

## Enforcement

The rules live in [`commitlint.config.mjs`](../../../commitlint.config.mjs) at the repository root,
and two checks apply them:

1. **The `commit-msg` git hook** (`.husky/commit-msg`) runs commitlint on every local commit and
   rejects a message that breaks the rules. Install the hooks once after cloning by running
   `npm install` at the repository root (see the README).
2. **The CI** (`commitlint` job in `.github/workflows/ci.yml`) runs commitlint on every commit of a
   pull request. A commit made with `git commit --no-verify` skips the hook but still fails the
   pull request.

Commits made before these checks existed are not rewritten and are not checked.

To test a message without committing, from the repository root:

```bash
printf 'feat: Add login\n\nWhy and what.\n' | npx commitlint
```
