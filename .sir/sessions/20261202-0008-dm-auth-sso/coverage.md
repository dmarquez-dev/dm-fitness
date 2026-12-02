# Coverage

<!-- Definition of done: one row per spec.md item. `Item`, `Covering task`, and
     `Gate 2` are written at Gate 2; `End state` is written at Gate 3. -->

| Item | Covering task | Gate 2 | End state |
|---|---|---|---|
| D1 OIDC challenge (code, S256, scopes, `/signin-oidc`, no form_post) | T2 | covered | met (T2 30/30) |
| D2 default-deny, 401 not 302, anonymous health/login/callback/OpenAPI | T2 | covered | met (T2 30/30) |
| D3 `returnUrl` allowed and rejected | T2 | covered | met (T2 30/30) |
| D4 `/api/auth/me` via current-user abstraction | T1, T2 | covered | met (T1 10/10, T2 30/30) |
| D5 logout deletes cookie, revokes, 204 | T2 | covered | met (T2 30/30) |
| D6 cookie flags; no token reaches JavaScript | T2 | covered | met (T2 30/30) |
| D7 `X-CSRF` required on state-changing requests | T2 | covered | met (T2 30/30) |
| D8 server-side refresh and failed refresh | T2 | covered | met (T2 30/30) |
| D9 credentialed CORS, unlisted origin, `*` refused | T2 | covered | met (T2 30/30) |
| D10 configuration keys and startup failure | T2, T6 | covered | met (T2 30/30, T6 6/6) |
| D11 build 0 warnings, tests pass without DM Auth | T1, T2 | covered | met (T1 10/10, T2 30/30) |
| D12 `client.ts` credentials and `X-CSRF` | T3 | covered | met (T3 25/25) |
| D13 provider, `useAuth`, header sign-in/out | T3, T4, T5 | covered | met (T3 25/25, T4 19/19, T5 14/14) |
| D14 `/account` behind guard; `/` public | T3, T4, T5 | covered | met (T3 25/25, T4 19/19, T5 14/14) |
| D15 native buttons, focus, 24×24, 320 px | T4, T5 | covered | met (T4 19/19, T5 14/14) |
| D16 lint, build, Vitest, Playwright | T3, T4, T5 | covered | met (T3 25/25, T4 19/19, T5 14/14) |
| D17 README registration, secrets, manual check | T6 | covered | met (T6 6/6) |
| D18 roadmap same-site note | T6 | covered | met (T6 6/6) |
| D19 Gate 3 removes the two backlog rows | orchestrator: `.sir/backlog.md` is edited at Gate 3 by the review phase and owned by no task | uncovered, orchestrator (Gate 2 Q2f, accepted); evidence: `git diff <merge-base>..HEAD -- .sir/backlog.md` on the session branch shows exactly the two named rows removed, recorded here at Gate 3 | met (applied after approval: `git diff -- .sir/backlog.md` against `main` in the main checkout, before the records commit carries it to the branch, shows exactly the two named rows removed and six Gate 3 rows appended) |
| D20 human sign-in round trip | orchestrator: a person observes it at Gate 3; T6 writes the steps | uncovered, orchestrator (Gate 2 Q2f, accepted); evidence: the user's answer to the Gate 3 human check, recorded in `report.md` | met (human check H1, user observed steps 4-6 pass at Gate 3: DM Fitness API and client run from the session worktree at `4bd188d`, against the local DM Auth API on `https://localhost:7259` with its client on `http://localhost:5174` via `Client__BaseUrl` and `Cors__AllowedOrigins__0` overrides) |

<!-- Contract operations: one row per declared contract operation. `Operation`,
     `Consuming task`, and `Gate 2` are written at Gate 2; `Implementing task`
     and `End state` are written at Gate 3. -->

| Operation | Implementing task | Consuming task | Gate 2 | End state |
|---|---|---|---|---|
| `ICurrentUser` (application-auth.cs) | T1 | T1 (handler) | covered | called: `src/DMFitness.Web/Common/Authentication/AuthenticationServiceCollectionExtensions.cs` (registration) and `HttpContextCurrentUser.cs` (implementation) |
| `GetCurrentUserQuery` via `IDispatcher.QueryAsync` (application-auth.cs) | T1 | T2 (`/api/auth/me`) | covered | called: `src/DMFitness.Web/Features/Auth/AuthEndpoints.cs` |
| `GET /api/auth/login` (auth-api.openapi.yaml) | T2 | T3 (`authApi.loginUrl`), T5 | covered | called: `src/DMFitness.Client/src/api/authApi.ts` (`loginUrl`) |
| `GET /api/auth/me` (auth-api.openapi.yaml) | T2 | T3 (`authApi.me`), T5 | covered | called: `src/DMFitness.Client/src/api/authApi.ts` (`me`) |
| `POST /api/auth/logout` (auth-api.openapi.yaml) | T2 | T3 (`authApi.logout`), T5 | covered | called: `src/DMFitness.Client/src/api/authApi.ts` (`logout`) |
| `authApi` (client-auth.md) | T3 | T4 (tests mock it), T5 (reviewer injection) | covered | called: `src/DMFitness.Client/src/auth/AuthProvider.tsx`, `src/api/authQueries.ts` (second search; absent at base) |
| `navigateTo` (client-auth.md) | T3 | T4 (tests mock it) | covered | called: `src/DMFitness.Client/src/auth/AuthProvider.tsx` (second search; absent at base) |
| `AuthProvider`, `useAuth` (client-auth.md) | T3 | T4 (`App`, `AppHeader`, `AccountPage`) | covered | called: `src/DMFitness.Client/src/App.tsx`, `src/components/AppHeader.tsx`, `src/pages/AccountPage.tsx` |
| `RequireAuth` (client-auth.md) | T3 | T4 (`router.tsx`) | covered | called: `src/DMFitness.Client/src/router.tsx` |
| `renderWithProviders` (client-auth.md) | T3 (unchanged from base) | T4 (tests) | covered | called (test seam): `src/DMFitness.Client/src/components/AppHeader.test.tsx` and the other component tests; no application caller, as a test helper |
| `AppHeader`, `AccountPage`, routes (client-ui.md) | T4 | T5, T6 | covered | called: `src/DMFitness.Client/src/router.tsx` (second search; absent at base) |
