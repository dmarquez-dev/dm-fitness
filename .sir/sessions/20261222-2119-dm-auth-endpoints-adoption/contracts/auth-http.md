# Contract: the API's anti-forgery header, CORS headers and sign-in and sign-out endpoints

Boundary between T1 (the API, `src/DMFitness.Web`) and T2 (the client, `src/DMFitness.Client`). Declarations only. Paths are relative to the repository root.

## O1. Anti-forgery header

| Field | Value |
|---|---|
| Name | `X-Requested-With` |
| Value | `XMLHttpRequest` |
| Methods that require it | `POST`, `PUT`, `PATCH`, `DELETE` |
| Accepted | the header present with exactly one value, equal to `XMLHttpRequest` by ordinal (case-sensitive) comparison |
| Refused | header absent; one value differing in any character, case included (`xmlhttprequest`); two or more values, even if each is `XMLHttpRequest`; only the retired header `X-CSRF` |
| Refusal response | `400`, `Content-Type: application/problem+json`, written before authentication runs, so the request reaches no endpoint and no session is ended |
| Methods that do not require it | every other method, `GET` included (unchanged) |

Source-tree owner of the declaration: `src/DMFitness.Web/Common/Security/CsrfHeaderMiddleware.cs`, constants `CsrfHeaderMiddleware.HeaderName` and `CsrfHeaderMiddleware.HeaderValue` (T1). The client cannot import a C# constant; its literal lives in `src/DMFitness.Client/src/api/client.ts` (T2), which sends it on every non-`GET` request and on no `GET`.

The retired header `X-CSRF` is neither required nor sufficient.

## O2. CORS allowed request headers

| Field | Value |
|---|---|
| Allowed request headers | `Content-Type`, `X-Requested-With` |
| Allowed origins | `Cors:AllowedOrigins` (unchanged), with credentials |

Source-tree owner: `src/DMFitness.Web/Program.cs`, the default policy's `WithHeaders(HeaderNames.ContentType, CsrfHeaderMiddleware.HeaderName)` (unchanged text; the value follows O1's constant). The e2e fixture `src/DMFitness.Client/tests/e2e/fixtures/api.ts` (T2) mirrors it in its stubbed preflight answer.

`X-CSRF` is not an allowed header.

## O3. Sign-in and sign-out endpoints

Mapped by the package `DMAuth.AspNetCore` 0.4.0 through one call to `MapDmAuthEndpoints` on the route group `/api`, inside `AuthEndpoints.MapAuthEndpoints` (`src/DMFitness.Web/Features/Auth/AuthEndpoints.cs`, T1). URLs unchanged. Both anonymous. OpenAPI tag `Auth`.

### `GET /api/auth/login?returnUrl=<url>`

Reached by browser navigation, never by fetch.

| Case | Response |
|---|---|
| `returnUrl` absolute `http`/`https`, scheme, host and port equal to an entry of `Cors:AllowedOrigins` | signed in: `302` to `returnUrl`; signed out: challenge to DM Auth, and the callback lands on `returnUrl` |
| `returnUrl` local, for example `/account` | as above, landing on that path **on the API's origin** |
| `returnUrl` missing, off-origin, protocol-relative (`//host/...`) or not `http`/`https` (`javascript:...`) | as above, landing on `/` **on the API's origin** |
| A failed callback (`access_denied`, invalid state) | `302` to the first `Cors:AllowedOrigins` entry followed by `/` (unchanged) |
| DM Auth unreachable during a refresh | `503` `application/problem+json` (unchanged) |

### `POST /api/auth/logout`

Carries O1's header; without it O1's refusal answers first.

| Case | Response |
|---|---|
| Session ended | `204`, no body; the session cookie is deleted |
| No session, or DM Auth refused the session's refresh | `401`, **no body and no `Content-Type`** |

Configuration consumed by O3: `DmAuthOptions.AllowedReturnOrigins` is set from `ClientOrigins.Values` (`Cors:AllowedOrigins`), and `DmAuthOptions.SignInFailureRedirectUri` is the first entry with any trailing `/` trimmed, followed by `/`, or `/` when the list is empty. An entry with a trailing slash fails startup at the `AddDmAuth` call with an `InvalidOperationException` whose message contains `AllowedReturnOrigins has an invalid entry at index <n>` (package `Internal/DmAuthOptionsValidator.cs:112-113`, called from `DmAuthServiceCollectionExtensions.cs:67`).

Consumer: `src/DMFitness.Client/src/api/authApi.ts` (unchanged; `loginUrl` builds the login URL, `logout` posts) and its test `src/DMFitness.Client/src/api/authApi.test.ts` (T2).
