# 12. Authenticate with short-lived JWTs and rotating refresh tokens.

Date: 2026-12-09

## Status

Accepted

## Context

Ticket 025 added `POST /api/v1/auth/login`, which returns a signed JWT access token. The API validates that token by its signature and expiration only; it does not look it
up anywhere. That makes the token cheap to validate, but it also means the server cannot revoke it: after a logout, a password change or the deletion of the account, a token
already issued keeps working until it expires.

Because it cannot be revoked, the access token must be short-lived, so that a stolen token works only for a few minutes. Today it lasts 5 minutes
(`Jwt:ExpirationTimeInMinutes`), and nothing renews it: when it expires, the user has to type the credentials again. Making it longer would fix the experience and widen the
window in which a stolen token is valid, with no way to end it early.

The client is an Angular single-page application. Whatever keeps the session alive lives in the browser, where an injected script can read JavaScript-accessible storage
such as `localStorage`. The API currently allows a different origin through CORS (`Cors:AllowedOrigins`), so any credential sent automatically by the browser, such as a
cookie, would cross origins.

The authentication needs a long session for the user with a short exposure window for each credential, and a way to end that session on the server.

## Alternatives Considered

- **A long-lived access token only.** Simplest, with no new table or endpoint. Rejected: a stolen token works for its whole lifetime, and logout or a password change cannot
end it.
- **A server-side session** (an opaque session id in a cookie, looked up on every request). Revocation is immediate and there is nothing to rotate. Rejected because every
request would read the session store, and every module or service that authenticates a request would need access to it. A JWT is validated with the key alone, which keeps
the modules independent and the API stateless for the scale-out and the extracted services planned in the roadmap (ADR 0006).
- **Keep the tokens in `localStorage`.** Survives a page reload with no extra request. Rejected: any script injected into the page reads it, so a single XSS hands over a
long session.
- **A refresh token that is also a JWT.** Could be validated without the database, but a refresh token must be revocable, which already requires a stored record. A
self-contained format adds parsing and a second signing concern for nothing. Rejected in favor of an opaque random value.
- **A refresh token that does not rotate.** Simpler: one record per session. Rejected: a stolen refresh token would work for days, and the server could not tell the thief
from the user.
- **Hash the refresh token with PBKDF2, like passwords.** Rejected: a slow hash protects low-entropy secrets chosen by people. A token of 256 random bits cannot be guessed, so
SHA-256 is enough and keeps every refresh cheap.
- **Store the refresh tokens inside the `Account` aggregate.** Rejected: an account would load all its tokens to change one, and two refreshes from different devices would
conflict on the same aggregate. A token only needs the account id; its rules (expiration, rotation, revocation) do not involve the account's state.
- **Front and API on different origins, with CORS allowing credentials.** Rejected: the cookie would need `SameSite=None`, which allows cross-site requests to send it, and
browsers increasingly block third-party cookies, so the session would break depending on the browser.
- **Keep the current session on a password change and end only the others.** Saves the user one login. Rejected: `PATCH /api/v1/accounts/me` cannot tell which session is the
current one, because the cookie is not sent outside `/api/v1/auth` and the access token carries only the account id. Ending all of them needs no exception, and it also covers a
stolen copy of the current session's token.

## Decision

- **The access token is a JWT that lasts 5 minutes** and is kept **in memory** by the front, never in `localStorage` or `sessionStorage`. It is returned in the response
body of login and refresh and sent in the `Authorization: Bearer` header.
- **The refresh token is opaque:** 32 bytes from `RandomNumberGenerator`, encoded as Base64Url. It lasts 7 days from the moment it is issued.
- **The refresh token travels only in a cookie** with `HttpOnly; Secure; SameSite=Strict; Path=/api/v1/auth`. It never appears in a response body. The path restricts the
cookie to the authentication endpoints, so no other request carries it.
- **Only the SHA-256 hash of the refresh token is stored**, in `authentication.refresh_tokens`, under a unique index. The plain value exists only in the cookie.
- **`RefreshToken` is its own aggregate**, with `AccountId`, `FamilyId`, `ExpiresAt` and `RevokedAt`. It references the account by id.
- **Every use rotates the token.** `POST /api/v1/auth/refresh` revokes the presented token, issues a new one in the same family, returns a new access token and replaces the
cookie. A family is the chain of tokens that started at one login.
- **Reuse revokes the family.** Presenting a token that was already rotated returns 401 and revokes every token of its family, because either the user or an attacker holds
a copy, and the server cannot tell which.
- **Logout ends the session and clears the cookie** (`POST /api/v1/auth/logout`). It revokes every token not revoked yet in the family of the presented token, not only the
presented one: the browser may still hold a token that was already rotated, and revoking only that one would leave the session alive. A token that does not exist also
answers 204 and clears the cookie, so logout is idempotent and does not reveal whether a token exists.
- **Logout does not require the access token**, because the refresh token already proves possession of the session: `/refresh` accepts it alone to extend that session.
Requiring the JWT would protect nothing, since whoever holds the cookie can get one from `/refresh`, and it would fail an honest user: with an expired access token the
logout would answer 401 before reaching the action and leave the user signed in. An access token sent with the request is ignored, so the cookie alone decides which session
ends. OAuth 2.0 token revocation (RFC 7009) follows the same idea: the client presents the token to revoke, and an unknown token is not an error.
- **A failed logout clears the cookie anyway.** A blank cookie answers 400 and an unexpected error, such as the database being down, answers 500; both responses
delete the cookie. Keeping it would leave the user signed in on that browser: the front refreshes the session when the page loads, so whoever opens the app next would be
inside the account. On a 500 nothing is saved, so the family stays active in the database (see Consequences).
- **A refresh that ends in a 500 keeps the cookie**, unlike logout, because the user asked to stay signed in. When the save fails the rotation is not stored, so the
presented token is still valid and the next refresh can succeed; clearing the cookie would turn a short outage into a forced login. A refresh that is refused (a blank,
unknown, expired or reused token) does clear it, because that token will never work again.
- **A password change ends every session of the account**, including the one that made the change. The new password and the revocation of every refresh token of the account are
saved in the same commit, so one never happens without the other. Someone who changes the password may suspect that another person has access, and a refresh token issued before
the change would otherwise keep working without the new password. The response is a 204 with no new tokens, and the user logs in again. Changing only the username ends no
session.
- **A client that disconnects cannot cancel a revocation.** Logout ignores the cancellation of the request, because the user already asked to leave and closing the tab does
not take that back. The account edit ignores it for the same reason: a password change cancelled before the commit would leave the old password and every session valid. A
refresh ignores it once the token is found, so a reused token revokes its family even if the caller, who may be the attacker, hangs up. The save of a successful rotation still
respects it: cancelling before the commit stores nothing and leaves the presented token valid, while saving a rotation whose cookie never reaches the browser would make the
next refresh look like reuse.
- **The front and the API share one origin behind a proxy**: the browser loads the app and calls `/api` from the same host. The app does not depend on CORS, and the CORS
policy never allows credentials.
- **Time is read from `TimeProvider`**, so expiration is tested with `FakeTimeProvider`.

## Consequences

Positive:

- The session lasts up to 7 days without asking for the password, while each access token is exposed for at most 5 minutes and 30 seconds.
- Script code cannot read the refresh token, and the access token disappears when the page closes.
- A leaked database does not hand over sessions: only hashes are stored.
- A stolen refresh token is detected the first time both the thief and the user use the same family, and the whole family stops working.
- Same origin removes preflights and credentialed CORS, and `SameSite=Strict` keeps cross-site requests from sending the cookie.

Negative:

- **An access token already issued stays valid for up to 5 minutes and 30 seconds** after logout, a password change or the deletion of the account: the 5 minutes
it lasts plus the 30 seconds of `ClockSkew` the API tolerates after the expiration. Revoking it would require a lookup on every request, which this decision avoids.
- **Concurrent requests on the same family are not detected.** `RefreshToken` has no concurrency token, so two requests that read the same token before either one saves both
succeed. Two refreshes with the same cookie that overlap both rotate it and leave two active tokens in the family; only a refresh that starts after the other one has saved
sees a rotated token, and then it is treated as reuse and logs the user out. A logout that overlaps a refresh revokes the token it read while the refresh saves a new one, so
the session survives the logout. A password change that overlaps a refresh has the same gap: the session being refreshed survives it. The fix is optimistic concurrency on
`RefreshToken` with the Postgres `xmin` column, the mechanism ticket 036 introduces for `Action`. Until then, the front must send only one refresh at a time and wait for it
before logging out.
- **A password change logs every device out without warning.** Each device, including the one that made the change, keeps working until the API stops accepting its access token,
at most 5 minutes and 30 seconds later, or until the page is reloaded. Its next refresh then answers 401 and clears the cookie, and the user has to log in with the new password.
- **That next refresh looks like reuse.** The device presents a revoked token, and `RefreshTokenRotationService` only checks that it is revoked, not why. It tries to revoke the
family again, which changes nothing because the password change already revoked all of it, and returns the same `RefreshToken.AlreadyRevoked` error. The result is correct, but
that error alone does not prove a theft: an alert built on it would also fire for every device logged out by a password change.
- **A response lost after the commit logs the user out.** If the connection drops when the rotation is already saved, the browser keeps the rotated token and its next refresh is
treated as reuse. Respecting the cancellation makes this rarer but cannot rule it out.
- **Whoever holds the refresh token can end the session.** This is accepted because the same person can already do worse with `/refresh`, which keeps the session alive.
`SameSite=Strict` stops other sites from triggering a logout with the user's cookie; a compromised subdomain could still do it, and the damage is one forced login.
- **Reloading the page loses the access token**, so the front makes a refresh call on startup before the first authenticated request.
- **Every login and refresh writes a row, and nothing deletes them.** With a 5-minute access token, a user active for one hour triggers 12 refreshes, three times as many as
with 15 minutes. Cleaning up expired and revoked tokens is out of scope for now and will need a scheduled job.
- **The deployment depends on a proxy** that serves the app and forwards `/api` to the API, in development and in production.
- **A session has no absolute maximum lifetime yet.** The 7 days count from each rotation, so a session used at least once a week never expires. The same holds for a copy of the token: whoever already holds one can keep rotating it indefinitely. A logout that fails with a 500 makes this worse, because it clears the cookie without revoking the family, so the user believes the session ended while the copy keeps working. The fix is a maximum lifetime per family, left for a future ticket.

## References

- ADR 0006, ADR 0011, ADR 0013
- https://datatracker.ietf.org/doc/html/rfc9700
- https://datatracker.ietf.org/doc/html/rfc7009
- https://developer.mozilla.org/docs/Web/HTTP/Headers/Set-Cookie
- https://learn.microsoft.com/aspnet/core/security/authentication/
