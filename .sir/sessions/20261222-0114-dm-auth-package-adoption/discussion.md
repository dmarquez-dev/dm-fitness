# DM Auth package adoption

Replace DM Fitness's hand-written DM Auth sign-in (`src/DMFitness.Web/Common/Authentication/`) with the `DMAuth.AspNetCore` 0.3.0 NuGet package, keeping every behaviour the app's integration tests check today. This finishes the DM Auth integration before the v1/MVP feature work goes on.

## Context

- The user asked for a readiness verdict on `DMAuth.AspNetCore` 0.3.0: a handoff brief for the DM Auth session if the package still lacks something, or the adoption in this session if it does not. **Verdict: ready. No handoff brief is needed.**
- Package source: `../dm-auth` at `5ca6e04` (`main`, equal to the remote tag `aspnetcore-v0.3.0`; the tag is not fetched locally), `src/DMAuth.AspNetCore/`, net10.0, `PackageLicenseExpression` MIT, depends on `Microsoft.AspNetCore.Authentication.OpenIdConnect` 10.0.3 (DM Fitness references 10.0.16, so the higher version wins). The package README is `../dm-auth/src/DMAuth.AspNetCore/README.md`.
- Publication: dm-auth's publish run 50941563125 pushed `DMAuth.AspNetCore.0.3.0.nupkg` to nuget.org, answered `Created` at 2026-12-22T01:09:59Z. At 01:15Z nuget.org's flat container still listed only 0.1.0 and 0.2.0, and `.../dmauth.aspnetcore/0.3.0/dmauth.aspnetcore.nuspec` answered 404, so the package was still being validated and indexed. **The spec phase checks that 0.3.0 restores before the manifest freezes.** If it still does not, that is an escalation, not a fallback to a local package source.
- Backlog row 27 (`.sir/backlog.md:27`) blocked this adoption on the package getting this app's two refresh fixes. 0.3.0 has both:
  - one shared refresh per refresh token, with its result reused for 30 s (`DmAuthSharedRefresh`, `_reuseWindow`)
  - a refresh when `expires_at` is missing or unreadable, storing a 5-minute `expires_at` when `expires_in` is absent (`DmAuthCookieEvents.NeedsRefresh` / `SaveTokens`)
- The other items row 27 kept in the app, and how 0.3.0 covers them:
  - 401/403 ProblemDetails with no redirect → `ApiMode = true`, which uses the titles `Sign-in is required.` / `Access is denied.`, the same as `SessionCookieEvents.cs:138-154` today
  - cookie name `DMFitness.Session` → `SessionCookieName`
  - always Secure outside Development → `RequireSecureCookies`
  - failed-sign-in redirect to the first client origin's root → `SignInFailureRedirectUri`, which takes an absolute http(s) URI, sends a 302 to exactly that value and logs a warning
  - The fallback policy, `ICurrentUser` and the `/api/auth` endpoints stay in the app. The package registers no policy and no endpoint unless `MapDmAuthEndpoints` is called.
- 0.3.0 also closes backlog rows 28 and 29 (`.sir/backlog.md:28`, `:29`):
  - Row 28: a refresh DM Auth cannot answer keeps the cookie, and a challenge answers 503 ProblemDetails `The session could not be refreshed.`
  - Row 29: `IDmAuthSignOut.SignOutAsync` calls `DmAuthSharedRefresh.EndReuse` before revoking.
- Differences the adoption has to absorb:
  - The package refuses an `http` authority; `DmAuthSettings.Read` accepted http. `appsettings.Development.json` (`https://localhost:7259`) and the test stub (`DmAuthStub.Authority` = `https://dm-auth.invalid`) are both https. Production is https.
  - The named backchannel `HttpClient` becomes `DMAuth.AspNetCore` (`DmAuthDefaults.HttpClientName`). The test harness puts its stub handler on `DmAuthTokenClient.HttpClientName` at `tests/DMFitness.Tests.Integration/Common/DMFitnessApiFactory.cs:93` and `WebApplicationFactoryExtensions.cs:65`.
  - `LogSecrecyTests.cs` asserts on the log categories `System.Net.Http.HttpClient.DmAuth` and `typeof(DmAuthTokenClient).FullName`, and `SharedTokenRefresherTests.cs` tests the type being deleted. Both have to target the package's behaviour instead.
  - The package's `/auth/login` honours only local return URLs. DM Fitness's client is on another origin and returns to an absolute client-origin URL (`ReturnUrlPolicy`), so the app keeps `/api/auth/login`.
  - The package writes its ProblemDetails with `Results.Problem(...).ExecuteAsync`, where the app wrote them through `IProblemDetailsService`. The existing tests show whether the body shape they assert is kept.
- `git grep` for the six classes being deleted, outside `.sir/`, matched these files:
  - the six class files themselves
  - `AuthenticationServiceCollectionExtensions.cs`, `AuthEndpoints.cs`, `Program.cs`
  - `tests/.../Auth/LogSecrecyTests.cs`, `tests/.../Auth/SharedTokenRefresherTests.cs`
  - `tests/.../Common/DMFitnessApiFactory.cs`, `tests/.../Common/WebApplicationFactoryExtensions.cs`

  Docs that describe the hand-written sign-in by behaviour rather than class name (README, `docs/`, ADRs) are found at spec.
- Client: `src/DMFitness.Client/src/api/authApi.ts:11` turns only a 401 into signed-out, so a 503 from `/api/auth/me` reaches the `error` state that `RequireAuth.tsx:22` and `AppHeader.tsx:51` already handle.
- Human-check setup for a local DM Auth is in `.sir/lessons.md` lines 19 and 20 (run DM Auth from a `git archive` copy in scratch; check the `ClientId` and pending migrations first). Lines 11 and 12 cover the port 5174 overrides and stopping the Vite child process.
- Auto-memory overrides the PR closeout at `memory/conventions-must-match-best-practice.md:18`; this session follows the plugin. Reword or remove those notes.

## Decisions

- Track: Standard. Branch type `refactor`, branch `refactor/dm-auth-package-adoption` (Gate 1).
- Reference `DMAuth.AspNetCore` version 0.3.0 from `src/DMFitness.Web/DMFitness.Web.csproj`. Register it with `AddDmAuth`, bound from the existing `Authentication:DmAuth` section, with:
  - `ApiMode = true`
  - `SessionCookieName = "DMFitness.Session"`
  - `RequireSecureCookies = !IsDevelopment()`
  - `SignInFailureRedirectUri` = the first client origin with its trailing slash trimmed, followed by `/`, as `ReturnUrlPolicy.Resolve(null, origins)` gives it today
- The configuration keys stay `Authentication:DmAuth:Authority`, `ClientId` and `ClientSecret`, so Key Vault and App Service settings do not change. The package's own validation replaces `DmAuthSettings.Read`, and an http authority is now refused.
- The cookie stays `DMFitness.Session` under the default cookie scheme name, so sessions signed in before the deploy stay valid after it.
- Delete `DmAuthTokenClient`, `RefreshedTokens`, `SessionCookieEvents`, `SharedTokenRefresher`, `SignInEvents` and `DmAuthSettings`.
- Keep in the app: the default-deny fallback policy, `ICurrentUser` / `HttpContextCurrentUser`, `ClientOrigins`, `ReturnUrlPolicy`, `CsrfHeaderMiddleware`, and the `/api/auth/login`, `/api/auth/me` and `/api/auth/logout` endpoints. `MapDmAuthEndpoints` is not mapped.
- `/api/auth/login` keeps its own OpenID Connect challenge with the client-origin return URL. During a DM Auth outage that challenge is forwarded to the cookie scheme and answers 503, which is the package's behaviour.
- **E1 (ambiguous, asked inside Gate 1):** while DM Auth cannot be reached, should `POST /api/auth/logout` still sign the user out? **Answer: allow anonymous.** Mark `/api/auth/logout` `AllowAnonymous`, call `IDmAuthSignOut.SignOutAsync`, and answer 204 when it returns true and 401 ProblemDetails `Sign-in is required.` when it returns false. `CsrfHeaderMiddleware` still guards the POST. The spec phase records E1 in `state.json`'s `escalations`, with the two options as offered: allow anonymous (recommended) or keep it behind the fallback policy.
- A refresh that cannot reach DM Auth answers 503 ProblemDetails and keeps the cookie. The client is not changed.
- Tests:
  - Point the integration test harness's stub handler at the `DMAuth.AspNetCore` named client.
  - Keep the behaviour tests in `tests/DMFitness.Tests.Integration/Auth/` passing. Change a test only where it names a deleted type or a log category, and say so per test.
  - Replace `SharedTokenRefresherTests` with behaviour tests through the app.
  - Add a test for row 28: one refresh fails with a connection error, so that request answers 503 with the cookie kept, and the next request answers 200 with rotated tokens.
  - Add a test for row 29: refresh, sign out with the new cookie, then send the old cookie and assert 401.
- Backlog: rows 27, 28 and 29 are closed by this session and removed at Gate 3.
- Human check: one sign-in, refresh and sign-out round trip against a local DM Auth.
