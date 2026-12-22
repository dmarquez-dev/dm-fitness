<!-- frozen: 20261222-0114-dm-auth-package-adoption, Gate 2 -->

# Contract: the API's sign-out endpoint and session behaviour after the DMAuth.AspNetCore swap

Declarations only. T1 implements every operation below; T2 tests through them over HTTP with
the integration harness (`DMFitnessApiFactory`, `DmAuthStub`, `SignInFlow`, `SessionCookie`).
Every ProblemDetails body below is `application/problem+json` and carries the members
`type`, `title`, `status` and `traceId`, as the app's `AddProblemDetails()` registration writes
them today.

## O1. `AuthenticationServiceCollectionExtensions.SessionCookieName`

- Declaration: `public const string SessionCookieName = "DMFitness.Session";`
- Type: `DMFitness.Web.Common.Authentication.AuthenticationServiceCollectionExtensions`
  (public static class, kept; it is not one of the six deleted classes).
- Source home: `src/DMFitness.Web/Common/Authentication/AuthenticationServiceCollectionExtensions.cs`,
  owned by T1. Consumers import it from there and never declare the name a second time.
- Value is the name the session cookie is issued, reissued and deleted under.

## O2. `POST /api/auth/logout`

- Route name `logout`, group `/api/auth`, tag `Auth`.
- Authorization: anonymous (`AllowAnonymous`). The default-deny fallback policy does not run for it.
- Request: no body. Header `X-CSRF: 1` required (`CsrfHeaderMiddleware.HeaderName`,
  `CsrfHeaderMiddleware.HeaderValue`). The session is read from the `DMFitness.Session` cookie.
- Handler dependency: `DMAuth.AspNetCore.IDmAuthSignOut`, called exactly once per request that
  passes the CSRF check.

| Condition | Status | Body | `Set-Cookie` for `DMFitness.Session` | Revocation request to DM Auth |
|---|---|---|---|---|
| `X-CSRF` header absent or not `1` | 400 | ProblemDetails (unchanged `CsrfHeaderMiddleware` answer) | none | none |
| `SignOutAsync` returns `true`: the request carried a session that authenticated | 204 | empty | deleted (`expires=Thu, 01 Jan 1970 00:00:00 GMT`) | one, form field `token` = the session's saved refresh token, with `client_id` and `client_secret` |
| `SignOutAsync` returns `true`: the session's refresh was unavailable in this request | 204 | empty | deleted | one, form field `token` = the refresh token the cookie holds |
| `SignOutAsync` returns `false`: no session cookie, or DM Auth refused the session's refresh | 401 | ProblemDetails, `title` = `Sign-in is required.`, `status` = 401, no `detail` member | none from the handler (a refused refresh's own cookie deletion may appear) | none |

- A revocation that DM Auth refuses, fails or times out does not change the 204.
- Never answers 503.
- Errors: cancellation of the request propagates as `OperationCanceledException` after the cookie
  is deleted; no other exception escapes the handler.
- After a 204, in the same process, a request carrying the session's cookie from before its last
  refresh is not given that refresh's tokens.

## O3. Session refresh outcome on any request carrying an expired session

Applies to every endpoint, protected or anonymous, including `GET /api/auth/me` and
`GET /api/auth/login`.

| DM Auth's answer to the refresh | Request outcome | `Set-Cookie` for `DMFitness.Session` |
|---|---|---|
| success with an `access_token` | authenticated; `GET /api/auth/me` answers 200 | reissued, holding the rotated `access_token` and `refresh_token` |
| 400 or 401 (refused), or no refresh token saved | unauthenticated; a protected endpoint answers 401 ProblemDetails `title` = `Sign-in is required.` | deleted |
| unreachable (`HttpRequestException`), timeout, any other status, or a malformed body (unavailable) | unauthenticated; a protected endpoint, and `GET /api/auth/login`, answer 503 ProblemDetails `title` = `The session could not be refreshed.`, `status` = 503 | none (the cookie is kept) |

- An unavailable refresh is not remembered: the next request with the same cookie refreshes again.
- Concurrent requests carrying one refresh token share one refresh; a request carrying the old
  cookie less than 30 seconds after a successful refresh reuses its tokens, and one arriving 30
  seconds or more after it starts a new refresh.
