# DM Auth package adoption

Replace DM Fitness's hand-written DM Auth sign-in with the `DMAuth.AspNetCore` 0.3.0 NuGet package, keeping every behaviour the app's integration tests check today.

## Context

The API signs users in through DM Auth with six hand-written classes in `src/DMFitness.Web/Common/Authentication/` (`DmAuthTokenClient`, `RefreshedTokens`, `SessionCookieEvents`, `SharedTokenRefresher`, `SignInEvents`, `DmAuthSettings`). DM Auth now publishes `DMAuth.AspNetCore` 0.3.0 (MIT, net10.0), which does the same work and has this app's two refresh fixes: one shared refresh per refresh token reused for 30 s, and a refresh when `expires_at` is missing or unreadable. It also closes two open backlog rows: a refresh DM Auth cannot answer keeps the cookie and answers 503, and sign-out drops the held refresh result. 0.3.0 restores from nuget.org (measured in the architect's scratch build). The DM Fitness client turns only a 401 into signed-out, so a 503 reaches the error state it already shows; the client is not changed. The full set of Gate 1 decisions is in `discussion.md`.

## Definition of done

1. `src/DMFitness.Web/DMFitness.Web.csproj` references `DMAuth.AspNetCore` 0.3.0, which restores from nuget.org.
2. `DmAuthTokenClient`, `RefreshedTokens`, `SessionCookieEvents`, `SharedTokenRefresher`, `SignInEvents` and `DmAuthSettings` no longer exist.
3. Nothing in `src/`, `tests/`, `docs/` or `README.md` refers to those six types.
4. `dotnet build src/DMFitness.sln` succeeds with 0 warnings and 0 errors.
5. `dotnet test src/DMFitness.sln` passes with 0 failures.
6. A request without a session to a protected endpoint answers 401 `application/problem+json` with no redirect.
7. The session cookie is still `DMFitness.Session`.
8. Outside Development, the session, correlation and nonce cookies are Secure on http requests.
9. A failed sign-in callback redirects to the first client origin's root.
10. `/api/auth/login` still returns to an absolute client-origin return URL.
11. The package's `/auth/login` and `/auth/logout` are not mapped.
12. The configuration keys stay `Authentication:DmAuth:Authority`, `ClientId` and `ClientSecret`.
13. An empty DM Auth key fails startup with an `InvalidOperationException` naming the setting.
14. An `http` authority fails startup.
15. When a refresh cannot reach DM Auth, the request answers 503 ProblemDetails titled `The session could not be refreshed.`
16. That 503 keeps the session cookie.
17. The next request, once DM Auth answers, succeeds with rotated tokens.
18. During a DM Auth outage, `/api/auth/login` answers 503 instead of redirecting.
19. `POST /api/auth/logout` while the session's refresh is unavailable answers 204.
20. That sign-out deletes the session cookie.
21. That sign-out attempts the revocation with the session's refresh token.
22. `POST /api/auth/logout` with no session answers 401 ProblemDetails titled `Sign-in is required.`
23. `POST /api/auth/logout` without the CSRF header still answers 400 and revokes nothing.
24. After a refresh and a sign-out with the new cookie, the old cookie answers 401.
25. An old cookie 30 seconds after a refresh starts a new refresh instead of reusing it.
26. Concurrent requests on one expired session share one refresh.
27. No log entry from a refresh, a sign-out or a failed sign-in contains a token or the client secret.
28. Every changed Auth test is changed only for a deleted type, a log category, or a Gate 2 decision (D1–D4), recorded per test.
29. README says the DM Auth authority must be https.
30. README's startup-error sentence matches what the API does.
31. `deployment.md` §14 names the warning prefix the package writes for a failed revocation.
32. The three backlog rows this session closes are removed: the 2026-12-19 azure-deployment row "Replace the hand-written DM Auth sign-in", and the two 2026-12-21 session-refresh-reliability rows "Keep the session when DM Auth cannot be reached during a refresh" and "Make sign-out drop the refresh result".
33. One sign-in, refresh and sign-out round trip against a local DM Auth succeeds (human check): signed in, the client shows the user; after the 1-minute access token expires, reloading the account page still shows the user and the response reissues `DMFitness.Session`; **Sign out** answers 204 and the header goes back to **Sign in**.

## Scope

The API's sign-in registration, the six classes it replaces, the `/api/auth` endpoints, the integration test harness and the Auth and Configuration tests that touch them, and the README and `docs/deployment.md` passages that describe the old behaviour.

### Not in scope

- The React client. No task owns a file under `src/DMFitness.Client/`.
- The package's own endpoints: `MapDmAuthEndpoints` is not mapped (T1 C12).
- A local package source: the package comes from nuget.org (T1 C1).
- Changing `DMAuth.AspNetCore` itself. Anything the package should do differently goes to the backlog as a request for DM Auth. Gate 2's D4 answer adds one such row at Gate 3: a refresh reused by an old cookie should save the refresh's absolute expiry, not one computed at reuse time.

### Gate 2 decisions

- D1: an empty DM Auth key fails startup with the package's message, which names the setting; the README sentence says so (T1 C27, T3 C2).
- D2: a failed sign-in is logged only by the package's warning, which names the exception type (T1 C23, C24).
- D3: the unusable-`expires_in` test sends a non-numeric string and still expects 5 minutes (T1 C25).
- D4: the reused-refresh expiry test becomes a bound of 0 to 30 s, and the package request goes to the backlog (T1 C26).
- D5: definition-of-done rows 32 and 33 are filled by the orchestrator at Gate 3 from the named evidence.

## Assumptions

| Question | Answer | Rung | Evidence |
|---|---|---|---|
| Does `DMAuth.AspNetCore` 0.3.0 restore from nuget.org? | Yes | 1 (measured) | nuget.org flat container lists 0.3.0; architect's scratch restore: `Installed DMAuth.AspNetCore 0.3.0 from https://api.nuget.org/v3/index.json` |
| Does the package add a vulnerable transitive package warning? | No; Web resolves Microsoft.Bcl.Cryptography 10.0.16 and the swapped solution builds with 0 warnings | 1 (measured) | architect's scratch swap build |
| Does the app keep its own `Microsoft.AspNetCore.Authentication.OpenIdConnect` reference? | Yes, at 10.0.16, which wins over the package's 10.0.3 | 1 | `src/DMFitness.Web/DMFitness.Web.csproj:17`; package csproj |
| How are the options bound? | Inside the `AddDmAuth` delegate, from the `Authentication:DmAuth` section, then the four app settings set in code | 1 | package `README.md:14-15,37`; `DmAuthServiceCollectionExtensions.cs:56-65` |
| Is the package's 401 body the same as today's? | Yes: `type`, `title` `Sign-in is required.`, `status`, `traceId`, because `ProblemHttpResult` writes through the app's `IProblemDetailsService` | 1 (measured) | architect's scratch probe of `/api/auth/me` and `/api/exercises` at base and after the swap |
| Title or detail for the logout 401 (E1)? | `title`; the `detail` form answers title `Unauthorized` | 1 (measured) | scratch probe; base `AuthEndpoints.cs:152-154` wrote `detail` but the fallback policy answered first |
| Is `.AllowAnonymous()` needed on logout for E1? | Yes; without it the outage logout answers 503 and revokes nothing | 1 (measured) | scratch injection |
| Does the test harness's static OpenID Connect configuration still reach the package's token client? | Yes; the client reads `OpenIdConnectOptions.ConfigurationManager` | 1 | package `Internal/DmAuthTokenClient.cs:31,174` |
| Which existing tests fail after a bare swap? | 9 of 124 integration results, all explained by deleted types, log categories, or D1–D4 | 1 (measured) | architect's scratch run |
| Does any test assert the old "The session ended because..." log line? | No | 1 | `git grep` finds it only in `SessionCookieEvents.cs:74` |
| Keep `AuthenticationServiceCollectionExtensions` and its `SessionCookieName` constant? | Yes; six test lines import it and stay unchanged | 4 | `grep -rn SessionCookieName tests` prints 6 |
| Can two tasks build at once in the worktree? | No: the test project references the Web project, so both write `src/DMFitness.Web/obj` and `bin`; T2 runs after T1, and T3 builds nothing | 1 | `tests/DMFitness.Tests.Integration/DMFitness.Tests.Integration.csproj:9` |
| `RequireSecureCookies = !IsDevelopment()` against the backend discipline's "never a branch on an environment name"? | The Gate 1 decision wins; today's code and the package README do the same | 1 | `AuthenticationServiceCollectionExtensions.cs:51-53`; package `README.md:37` |
| Which docs describe the hand-written behaviour? | Only `README.md:153-160` and `docs/deployment.md:978-986`; the roadmap and vision do not | 1 | `git grep` over `*.md` outside `.sir/` |
| Does the access-token expiry drift on a reused refresh (D4) matter in the app? | Only by delaying a refresh by up to 30 s: nothing in `src/` sends the access token anywhere | 1 | `grep access_token src` matches only files being deleted or rewritten |

## Contracts

- [`contracts/auth-session.md`](contracts/auth-session.md): O1 `SessionCookieName`, O2 `POST /api/auth/logout`, O3 the refresh outcome on any request.

## Open questions

None. D1–D4 are asked at Gate 2.
