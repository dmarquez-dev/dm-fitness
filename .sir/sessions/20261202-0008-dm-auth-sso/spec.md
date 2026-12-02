# DM Auth SSO sign-in

Sign in to DM Fitness through DM Auth with the API as a backend-for-frontend, so every API request
has a signed-in owner and no token reaches JavaScript.

## Context

- Roadmap Milestone 2 item 2 (`docs/roadmap.md:37-39`) and the backlog row *Add sign-in through DM
  Auth SSO to the API and the client* (from `20261120-0335-foundation`); the backlog row *Align
  `src/DMFitness.Client/src/api/client.ts:25-27` (no credentials …)* is settled by the same decision.
- Today the API has no authentication: `src/DMFitness.Web/Program.cs:54-59` builds a CORS policy
  with named origins, `GET` only and no credentials, and `client.ts:25-27` sends no credentials.
- DM Auth (`../dm-auth`) is the user's OAuth 2.0 + OIDC server: Authorization Code + PKCE S256,
  RSA-signed JWTs, 15-minute access tokens, 30-day rotating refresh tokens, `client_secret_post`
  for confidential clients, and no end-session endpoint.
- Gate 1 (E1) chose backend-for-frontend: the API is a confidential OIDC client, the session lives
  in an HttpOnly cookie, the client sends `credentials: 'include'`, and CORS calls
  `AllowCredentials` with named origins. That matches dm-conventions as written, so nothing in
  `../dm-conventions` changes.

## Definition of done

API (`src/DMFitness.Web`, `src/DMFitness.Application`, `tests/`):

- [ ] D1. The API registers cookie authentication plus OpenID Connect against DM Auth. An integration test of the sign-in challenge sees a redirect to the (stubbed) authority's authorize endpoint carrying `response_type=code`, `code_challenge_method=S256`, a `code_challenge`, the scopes `openid profile email offline_access`, and a `redirect_uri` ending `/signin-oidc`. It carries no `response_mode=form_post`.
- [ ] D2. Every API endpoint requires a signed-in user unless it is explicitly marked anonymous. `/health`, `/health/ready`, the sign-in start, the OIDC callback and (when enabled) the OpenAPI document are anonymous. An unauthenticated request to a protected endpoint gets `401` with a ProblemDetails body, never a `302`.
- [ ] D3. `GET /api/auth/login?returnUrl=<url>` starts sign-in and, after the callback, lands the browser on `returnUrl` only when its origin is one of the configured client origins. Any other `returnUrl`, including an absolute URL to another origin or a protocol-relative one, lands on the client origin's root. Integration tests cover an allowed and a rejected `returnUrl`.
- [ ] D4. `GET /api/auth/me` returns `200` with `{ sub, name, email }` for a signed-in user, read through an Application-layer current-user abstraction by a query handler. It returns `401` when signed out.
- [ ] D5. `POST /api/auth/logout` deletes the session cookie, asks DM Auth's revocation endpoint to revoke the refresh token (a revocation failure still signs out) and returns `204`.
- [ ] D6. The session cookie is `HttpOnly`, `SameSite=Lax`, and `Secure` whenever the request is HTTPS. No access, ID or refresh token appears in any response body or in a cookie JavaScript can read.
- [ ] D7. A state-changing request (`POST`, `PUT`, `PATCH`, `DELETE`) to the API without the anti-forgery header `X-CSRF: 1` is rejected with `400` ProblemDetails before it reaches its handler. The same request with the header proceeds. `GET` needs no header.
- [ ] D8. When the saved access token has expired, the API redeems the refresh token at DM Auth's token endpoint, using `client_secret_post`, and stores the rotated tokens. If that refresh fails, the session ends, so the request gets `401`. Both paths are covered by integration tests against a stubbed token endpoint.
- [ ] D9. The CORS policy admits only the configured origins, calls `AllowCredentials`, allows `GET`, `POST`, `PUT`, `PATCH` and `DELETE` and the headers `Content-Type` and `X-CSRF`. A preflight from a listed origin gets `Access-Control-Allow-Credentials: true`, and one from an unlisted origin gets no CORS headers. Startup refuses a `*` origin.
- [ ] D10. `Authentication:DmAuth:Authority` is set in `appsettings.Development.json` to a local DM Auth (`https://localhost:7259`). `Authentication:DmAuth:ClientId` and `Authentication:DmAuth:ClientSecret` are null in every committed file and come from `dotnet user-secrets` (the Web project gains a `UserSecretsId`) or from Key Vault. They can't be committed because DM Auth generates the client id at registration. On every host, startup fails with a message naming the missing key when any of the three is absent. The integration-test factory supplies all three. (Reworded at Gate 2, Q2a.)
- [ ] D11. `dotnet build src/DMFitness.sln` has 0 warnings and 0 errors, and `dotnet test src/DMFitness.sln` passes with no network call to DM Auth.

Client (`src/DMFitness.Client`):

- [ ] D12. `src/api/client.ts` sends `credentials: 'include'` on every request and `X-CSRF: 1` on every non-`GET` request. The no-credentials comment at `client.ts:25-27` is gone.
- [ ] D13. An auth provider and a `useAuth` hook expose the signed-in state from `GET /api/auth/me` through TanStack Query, where a `401` means signed out. A header on every page shows **Sign in** when signed out, and the user's name with **Sign out** when signed in. Sign in navigates the browser to the API's `/api/auth/login` with the current URL as `returnUrl`. Sign out posts to `/api/auth/logout` and the header returns to **Sign in**.
- [ ] D14. A route guard protects a new `/account` route that shows the signed-in user's name and email. Visiting `/account` signed out sends the browser to sign-in with `/account` as the return URL. `/`, the health page, stays public.
- [ ] D15. The sign-in and sign-out controls are native buttons with accessible names, keyboard operable, with a visible focus indicator and a target of at least 24×24 CSS px (WCAG 2.2 AA 2.5.8). The header lays out without horizontal scroll at a 320 px viewport.
- [ ] D16. `npm run lint`, `npm run build`, `npm test` and `npm run test:e2e` pass in `src/DMFitness.Client`, with the API stubbed. Vitest covers the wrapper's credentials and header, the provider's signed-in and signed-out states, and the guard. Playwright covers signed out → the **Sign in** target and signed in → the name shown → **Sign out**.

Docs and records:

- [ ] D17. `README.md` explains how to register a confidential DM Fitness client in a local DM Auth (client type, redirect URI `http://localhost:5080/signin-oidc`, scopes), store its secret with `dotnet user-secrets`, and run the manual sign-in round trip.
- [ ] D18. `docs/roadmap.md` Milestone 3 item 10 (Deploy to Azure) states the same-site constraint: the client and the API must be served on the same site (or the API behind the client's origin) for the `SameSite=Lax` session cookie to reach the API.
- [ ] D19. At Gate 3 the two backlog rows from `20261120-0335-foundation` beginning *Add sign-in through DM Auth SSO* and *Align `src/DMFitness.Client/src/api/client.ts:25-27`* are removed, and no other row is removed for this work.
- [ ] D20. Human check: against a local DM Auth with a registered confidential client, sign in from the client, see your name in the header and your name and email on `/account`, sign out, and see **Sign in** again.

## Scope

The API's authentication, authorization default, auth endpoints, CSRF check and CORS policy; the
Application-layer current-user abstraction and who-am-I query; the client's fetch wrapper, auth
provider, header, `/account` route and guard; their tests; README and roadmap notes.

### Not in scope

- Any change to `../dm-auth` (including its discovery document advertising only `none` at `DiscoveryController.cs:40`) or to `../dm-conventions`.
- A persisted user table or any database migration: the owner is identified by the token's `sub` until a Milestone 3 feature needs a per-user row.
- Single sign-out at DM Auth: it exposes no end-session endpoint, so signing out of DM Fitness leaves the DM Auth browser session in place.
- Server-side session storage and Data Protection key persistence for Azure. They belong to the deployment session (backlog row *Deploy to Azure*).
- The health contract's 500-versus-400 backlog row (from `20261120-0335-foundation`), because no endpoint here raises a `DomainException`.

## Assumptions

| Question | Answer | Rung | Evidence |
|---|---|---|---|
| Which library runs the OIDC client? | Microsoft's `Microsoft.AspNetCore.Authentication.OpenIdConnect` (MIT, version-matched to the repo's `Microsoft.AspNetCore.*` 10.0.15) plus the built-in cookie handler; not Duende BFF (commercial licence) or a hand-rolled flow. **Approved at Gate 2 (E2), because it adds a dependency.** | 1 | `src/DMFitness.Web/DMFitness.Web.csproj` (`Microsoft.AspNetCore.OpenApi` 10.0.15); memory *conventions-must-match-best-practice* (avoid licence-risk packages) |
| How does DM Auth return the authorization code? | Always on the query string; it ignores `response_mode`. The handler therefore sets `ResponseMode = query` (its default is `form_post`). | 1 | `../dm-auth/src/DMAuth.Web/Auth/AuthController.cs:293` (`BuildCodeRedirectUrl` adds `code` and `state` to the query); `Requests/AuthorizeRequest.cs` binds no `response_mode` |
| How does a confidential client authenticate at the token endpoint? | `client_secret_post`, which is how the handler sends a configured `ClientSecret`. DM Auth's discovery advertises only `none`, but the handler does not read that field. | 1 | `../dm-auth/src/DMAuth.Application/Features/Auth/ExchangeToken/ExchangeTokenCommand.cs:26`; `../dm-auth/src/DMAuth.Web/Discovery/DiscoveryController.cs:40` |
| Where do `name` and `email` come from? | The ID token, which carries `sub`, `name` and `email` for those scopes, so the userinfo endpoint is not called. | 1 | `../dm-auth/src/DMAuth.Infrastructure/Services/TokenService.cs:99`, `:111`, `:116` |
| Can the callback be plain HTTP in development? | Yes. DM Auth accepts `http` redirect URIs on localhost, so `http://localhost:5080/signin-oidc` registers. | 1 | `../dm-auth/src/DMAuth.Domain/Policies/RedirectUriPolicy.cs:41` |
| How is the cookie session tied to DM Auth's tokens? | Tokens are saved in the encrypted auth cookie (`SaveTokens`). On each request the cookie handler checks the access token's expiry, refreshes through the 30-day rotating refresh token when it has expired, and rejects the principal if the refresh fails. The session therefore lasts at most as long as the refresh token and ends within 15 minutes of an upstream revocation. | 1 | `../dm-auth/src/DMAuth.Application/Features/Auth/ExchangeToken/ExchangeTokenHandler.cs:156` (30 days); `../dm-auth/src/DMAuth.Web/appsettings.json:14` (15 min); discussion.md, Decisions |
| How is sign-out done without an end-session endpoint? | Delete the local cookie and revoke the refresh token at `/connect/revoke` (RFC 7009). The DM Auth browser session stays. | 1 | `../dm-auth/src/DMAuth.Web/Discovery/Documents/DiscoveryDocument.cs` (no `end_session_endpoint`); `AuthController.cs` `revoke` action |
| Which CSRF protection? | `SameSite=Lax` on the session cookie, plus a required custom header `X-CSRF: 1` on state-changing requests. A custom header forces a CORS preflight, which only the named origins pass. | 4 | Judgment following the BFF pattern in the IETF draft *OAuth 2.0 for Browser-Based Applications* and OWASP's CSRF cheat sheet (custom request headers); not looked up this session |
| Which `SameSite` for the session and the OIDC correlation/nonce cookies? | `Lax` for all of them, `Secure` same-as-request. With query response mode the callback is a top-level `GET`, so `Lax` cookies are sent. `localhost:5173` and `localhost:5080` are the same site. | 1 | discussion.md, Decisions (same-site constraint); AuthController.cs:293 (query redirect) |
| What does an unauthenticated API call get? | `401` ProblemDetails, never a redirect, because the SPA handles navigation. `/api/auth/me` returning `401` is the client's signed-out signal and is not redirected. | 1 | `disciplines/architecture.md` ADR-007 (cookie redirect events return 401/403); `disciplines/frontend.md` §3 (no redirect for a session check) |
| Where do the auth routes live? | A `MapGroup("/api/auth")` feature in `src/DMFitness.Web/Features/Auth`, mirroring `Features/Health`. The callback stays at the handler's default `/signin-oidc`. | 1 | `src/DMFitness.Web/Features/Health/HealthEndpoints.cs`; `disciplines/backend.md` (`MapGroup("/api/users")` example) |
| Which route is the first protected one? | A new `/account` page showing name and email. `/` (health) stays public so the API status is visible signed out. | 4 | D14; discussion.md asks for a protected-route guard and names no route |
| How do tests avoid a live DM Auth? | The integration host gives the OIDC handler a static configuration (no discovery fetch) and a stub backchannel for the token and revocation endpoints. Protected-endpoint tests sign in through a test-only path. Vitest and Playwright stub the API, as they do today. | 1 | `tests/DMFitness.Tests.Integration/Common/DMFitnessApiFactory.cs`; CLAUDE.md (`test:e2e` stubs the API) |
| What `returnUrl` values are honoured? | Only an absolute http(s) URL whose origin is an entry of `Cors:AllowedOrigins`. Anything else lands on the first entry plus `/`. | 1 | `src/DMFitness.Web/Program.cs:38-40` (the existing origin list); `contracts/auth-api.openapi.yaml` |
| When does the `X-CSRF` check run? | Before authorization and before any handler, signed in or not. | 4 | Judgment: a missing header is rejected the same way whatever the session state; `contracts/auth-api.openapi.yaml` |
| What does sign-out do in the client? | It navigates the SPA to `/` first, so the `/account` guard does not start a new sign-in, then awaits the logout. | 4 | Judgment; `contracts/client-ui.md` |
| What does the header show if `name` is missing? | `name`, else `email`, else `sub`, because DM Auth omits `name` and `email` when they are unset. | 1 | `../dm-auth/src/DMAuth.Infrastructure/Services/TokenService.cs:109-116` |
| Does `/connect/revoke` authenticate the client? | No. It binds only the form field `token`. | 1 | `../dm-auth/src/DMAuth.Web/Auth/AuthController.cs:220`; `Requests/RevokeTokenRequest.cs:14` |
| Where the backend discipline disagrees with the contract, which wins? | The contract. A null current user maps to `401`, not the discipline's `404` for a missing record (backend-conventions §2). The session cookie is `SameSite=Lax`, not the `Strict` of ADR-007's own dashboard, because DM Auth's callback is a cross-site redirect. | 1 | `contracts/application-auth.cs`; `disciplines/architecture.md` ADR-007; sir-disciplines (the contract wins) |
| Can tasks build concurrently? | Two `dotnet` builds over `src/DMFitness.sln` cannot, because they share `obj/` and `bin/`. Two npm tasks cannot either, because they share `node_modules/.tmp`, `dist/` and port 5173. A `dotnet` task and an npm task can. So T2 follows T1, T3 → T4 → T5 run in series, and T1 ∥ T3 and T2 ∥ T4/T5 run in parallel. | 1 | `src/DMFitness.sln`; `src/DMFitness.Client/package.json` (`tsc -b`); `playwright.config.ts` (port 5173) |
| Is the client toolchain installed in the worktree? | Yes, as authorised at Gate 2 (Q3). `npm ci` runs in `src/DMFitness.Client` before T3 is dispatched, and `npx playwright install chromium` runs before T5. | 1 | Gate 2 answer; `state.json` verification record (the npm commands were not runnable at setup) |
| Is the foundation session's health contract (no credentials) corrected? | No. It was right when written, and this session supersedes it in code. A closed record is left as it is. | 1 | `.sir/sessions/20261120-0335-foundation/contracts/health-api.openapi.yaml`; sir-core rule on closed records |

## Contracts

- [`contracts/application-auth.cs`](contracts/application-auth.cs): `ICurrentUser`, `GetCurrentUserQuery`, `CurrentUserDto` (T1 declares, T2 implements `ICurrentUser` and dispatches the query).
- [`contracts/auth-api.openapi.yaml`](contracts/auth-api.openapi.yaml): `/api/auth/login`, `/api/auth/me`, `/api/auth/logout`, the configuration keys, the cookie and OIDC rules, the default-deny policy, `X-CSRF` and credentialed CORS (T2 implements; T3, T5 and T6 consume).
- [`contracts/client-auth.md`](contracts/client-auth.md): `CurrentUser`, `client.ts` behaviour, `authApi`, `navigateTo`, `AuthProvider`, `useAuth`, `RequireAuth`, `renderWithProviders` (T3 implements; T4 and T5 consume).
- [`contracts/client-ui.md`](contracts/client-ui.md): routes, `AppHeader` states, `AccountPage` (T4 implements; T5 and T6 consume).

## Open questions

None. E2 (the new dependency) was approved at Gate 2.
