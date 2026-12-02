sir-sdlc 1.0.62 — Gate 3 report — 20261202-0008-dm-auth-sso

**Decisions needed:** none blocking — Gate 3 asks a disposition on 6 findings in section 4, plus 1 item the spec routed to the backlog; every escalation in `state.json` is resolved, with no deferred action.

## 2. Acceptance criteria

104 criteria across 6 tasks, all 104 met (`validate.mjs criteria` over `manifest.json`). Every row lives in `reviews/<task-id>.md`.

- **T1** · backend · 10 criteria · 10 met
- **T2** · backend · 30 criteria · 30 met
- **T3** · frontend · 25 criteria · 25 met
- **T4** · frontend · 19 criteria · 19 met
- **T5** · test · 14 criteria · 14 met
- **T6** · architecture · 6 criteria · 6 met

Criteria resting on a demonstration, in the review files' own words: 52 criteria, in 49 rows.

- **T1-3** · met · red step; injected defect: `HandleAsync_WithSignedInUser_ReturnsDtoWithSubjectNameAndEmail` failed with `currentUser.Name,` → `currentUser.Email,` injected at `GetCurrentUserQueryHandler.cs:40`. The red step was a build failure before the production files existed (CS0234, CS0246).
- **T1-4** · met · injected defect: failed with `currentUser.Name ?? string.Empty,` injected at handler line 40.
- **T1-5** · met · injected defect: `IsNullOrEmpty` injected at handler line 32 failed only the whitespace row, and `subject == "never"` failed all 3 rows.
- **T1-6** · met · injected defect: failed with "No handler is registered" when `if (definition == typeof(IQueryHandler<,>) && handlerType.IsPublic && false)` was injected at `DependencyInjection.cs:71`.
- **T2-4** · met · injected defect: `if (value is null)` at `DmAuthSettings.cs:105` turned the ClientId and ClientSecret cases red; a second defect, the Authority default fallback at the Require call, turned the Authority case red.
- **T2-5** · met · injected defect: deleting `options.Scope.Add("offline_access");` at `AuthenticationServiceCollectionExtensions.cs:83` turned it red.
- **T2-7** · met · injected defect: making OIDC the default challenge scheme produced 302.
- **T2-9** · met · injected defect: removing `.AllowAnonymous();` at `HealthEndpoints.cs:29`, and separately `.MapOpenApi().AllowAnonymous();` → `.MapOpenApi();` at `Program.cs:93`, each turned their tests to 401.
- **T2-10** · met · injected defect: `&& target.Port != allowed.Port);` in `ReturnUrlPolicy.cs` turned it red.
- **T2-11** · met · injected defect: `Uri.IsWellFormedUriString(returnUrl, UriKind.Absolute)` turned the two absolute-URL cases red; `//evil.example/account` and `/account` are not absolute URLs, so no defect of that shape could turn them red.
- **T2-12** · met · injected defect: `FindClaim("email")` for Subject in `HttpContextCurrentUser.cs` turned it red.
- **T2-14** · met · injected defect: the inverted guard in LogoutAsync turned it red.
- **T2-15** · met · injected defect: a rethrow on a failed revoke turned both cases to 500.
- **T2-16** · met · injected defect: `SameSiteMode.Strict` at line 61 turned it red.
- **T2-17** · met · injected defect: `CookieSecurePolicy.None` at line 62 turned it red.
- **T2-18** · met · injected defect: `options.NonceCookie.HttpOnly = false;` at line 88 turned it red.
- **T2-19** · met · injected defect: a `/me` that echoes the access token turned it red.
- **T2-20** · met · injected defect: `|| true)` in `CsrfHeaderMiddleware.cs` turned all 4 red.
- **T2-21** · met · injected defect: `|| context.Request.Headers.ContainsKey(HeaderName))` produced 204.
- **T2-22** · met · injected defect: `Value = refreshToken!` in `SessionCookieEvents.cs` turned it red.
- **T2-23** · met · injected defect: removing RejectPrincipal and SignOut produced 200.
- **T2-25** · met · injected defect: removing `.AllowCredentials()` turned all 5 red.
- **T2-26** · met · injected defect: `.SetIsOriginAllowed(_ => true)` turned it red.
- **T2-27** · met · injected defect: removing the check in `ClientOrigins.cs` turned it red.
- **T3-2, T3-3** · met · injected defect: red under `credentials: 'same-origin',` at `client.ts:36`; T3-2 also under `if (method !== 'HEAD') headers['X-CSRF'] = '1'` at `client.ts:27`, and T3-3's PATCH and DELETE also under `if (method === 'POST') headers['X-CSRF'] = '1'` at `client.ts:27`.
- **T3-6** · met · injected defect: red under `err.status === 403) return null` at `authApi.ts:11` and under `/api/users/me` at `authApi.ts:9`.
- **T3-7** · met · injected defect: red under `apiClient.delete<void>('/api/auth/logout')` at `authApi.ts:16`.
- **T3-8** · met · injected defect: red under `encodeURI(returnUrl)` at `authApi.ts:20`.
- **T3-9** · met · injected defect: red under `data ? 'signedOut' : 'signedOut'` at `AuthProvider.tsx:23`.
- **T3-10** · met · injected defect: red under `data ? 'signedIn' : 'loading'` at `AuthProvider.tsx:23`.
- **T3-11** · met · injected defect: red under the error→signedOut and pending→signedOut injections at `AuthProvider.tsx:23`.
- **T3-12** · met · injected defect: red under `returnUrl ?? window.location.pathname))` at `AuthProvider.tsx:27`.
- **T3-13** · met · injected defect: red under `(current) => current` at `AuthProvider.tsx:32` and under `.catch(() => undefined)` at `AuthProvider.tsx:31`.
- **T3-14** · met · injected defect: red under `if (value === undefined) throw` at `useAuth.ts:9`.
- **T3-16** · met · injected defect: red under `signIn(window.location.origin)` at `RequireAuth.tsx:17`.
- **T3-17, T3-18** · met · injected defect: T3-17 red under `if (status === 'loading') return children` and `if (status === 'signedIn') return null` at `RequireAuth.tsx:20`, and under `if (status === 'loading' || signInStarted.current) return` at `:15`; T3-18's pending and alert tests red under the `:20`, `:24` (`role="status"`) and `:15` injections.
- **T4-2** · met · injected defect: failed under `status === 'error' ? (` at `AppHeader.tsx:41`.
- **T4-3** · met · injected defect: failed under `{user.sub}` at `AppHeader.tsx:36`.
- **T4-4** · met · injected defect: failed under `return user.name ?? user.sub` at `AppHeader.tsx:11`.
- **T4-5** · met · injected defect: failed under `) : <button type="button">Sign in</button>}` at `AppHeader.tsx:45`.
- **T4-6** · met · injected defect: failed under `status === 'signedOut' ? (` at `AppHeader.tsx:41`.
- **T4-7** · met · injected defect: failed under `onClick={() => signIn('/')}` at `AppHeader.tsx:42`.
- **T4-8** · met · injected defect: failed under `await signOut().then(() => signIn())` at `AppHeader.tsx:24`.
- **T4-9** · met · injected defect: failed under `setSignOutFailed(false)` at `AppHeader.tsx:26`, the `catch` site.
- **T4-10, T4-11** · met · injected defect: T4-10 failed under `{user?.email ?? notProvided}` at `AccountPage.tsx:14`; T4-11 under `const notProvided = ''` at `AccountPage.tsx:3`.
- **T5-2** · met · reviewer-reproduced: with `/api/auth/login?returnUrl=` changed to `/api/auth/signin?returnUrl=` at `authApi.ts:20`, `auth.spec.ts:44` failed with Expected "/api/auth/login", Received "/api/auth/signin".
- **T5-3** · met · reviewer-reproduced: with `await signOut()` changed to `await Promise.resolve(signOut)` at `AppHeader.tsx:24`, `auth.spec.ts:91` failed with "page.waitForRequest: Test timeout of 30000ms exceeded."
- **T5-4** · met · reviewer-reproduced: with `component: GuardedAccountPage,` changed to `component: AccountPage,` at `router.tsx:43`, `auth.spec.ts:112` failed with "page.waitForRequest: Test timeout of 30000ms exceeded."
- **T5-6** · met · reviewer-reproduced: with the button class at `AppHeader.tsx:8` shrunk to `px-0 py-0 text-xs leading-none`, `auth.spec.ts:136` failed with "Expected: >= 24 Received: 14".

**Coverage, as mapped at Gate 2 and checked at Gate 3** (`coverage.md`): 18 of 20 definition-of-done rows met through their covering tasks' verdicts, and all 11 contract operations called. Exceptions:

- **D19** · uncovered at Gate 2, orchestrator (Gate 2 Q2f, accepted) · applied after approval: the backlog edit removes the two named rows, and the settled value lands in `coverage.md`.
- **D20** · uncovered at Gate 2, orchestrator (Gate 2 Q2f, accepted) · decided by human check H1.
- **`renderWithProviders`** · called (test seam): unchanged from base, a test helper called only by the component tests, its Gate 2 consumer (T4 tests).

**Limits:** none — every verification command ran in the worktree.

**Human checks** (Gate 1 listed one; this is that one, and T2's and T6's human observations restate it):

- **H1, D20 sign-in round trip against a local DM Auth.** It touches real data: your local DM Auth database (the client registration and a sign-in session with its refresh tokens). DM Fitness's own database is not touched, and nothing migrates.
  1. In DM Auth at `https://localhost:7259`, register a Confidential client with redirect URI `http://localhost:5080/signin-oidc` and scopes `openid profile email offline_access` (README "Configuration" in the worktree).
  2. Store its id and secret: `dotnet user-secrets set "Authentication:DmAuth:ClientId" "<client-id>" --project C:/Users/dmarq/Development/Repos/dm-fitness/.claude-worktrees/20261202-0008-dm-auth-sso/src/DMFitness.Web`, and the same for `Authentication:DmAuth:ClientSecret`. User secrets live in your profile, so they outlive the worktree.
  3. Start the API: `dotnet run --project C:/Users/dmarq/Development/Repos/dm-fitness/.claude-worktrees/20261202-0008-dm-auth-sso/src/DMFitness.Web`. Start the client: `npm --prefix C:/Users/dmarq/Development/Repos/dm-fitness/.claude-worktrees/20261202-0008-dm-auth-sso/src/DMFitness.Client run dev` (port 5173 must be free).
  4. Open `http://localhost:5173`. Pass: the header shows **Sign in**. Select it, sign in at DM Auth, and come back to the client. Pass: the header shows your name and **Sign out**.
  5. Open `http://localhost:5173/account`. Pass: the **Account** page shows your name and email.
  6. Select **Sign out**. Pass: the header shows **Sign in** again. Fail at any step: say which step and what you saw.
  7. Stop both servers before you answer the approval: the worktree is removed when the pull request merges, and a running server holds its folder open.

  After the merge, the same check runs from the main checkout as README "Checking it by hand", sign-in steps 1-6.

## 3. What ran

- **T1** · sir-backend-engineer, then sir-reviewer · backend · opus / opus · 1 review · 0 rounds · 0 redispatches · 9088255
- **T2** · sir-backend-engineer, then sir-reviewer · backend · opus / opus · 1 review · 0 rounds · 0 redispatches · 8348ab4
- **T3** · sir-frontend-engineer, then sir-reviewer · frontend · opus / opus · 1 review · 0 rounds · 0 redispatches · 85869bb
- **T4** · sir-frontend-engineer, then sir-reviewer · frontend · opus / opus · 1 review · 0 rounds · 0 redispatches · 2dd5fc3
- **T5** · sir-test-engineer, then sir-reviewer · test · opus / opus · 1 review · 0 rounds · 0 redispatches · 4bd188d
- **T6** · sir-architect, then sir-reviewer · architecture · opus / opus · 1 review · 0 rounds · 0 redispatches · 34a0470

T5's implementer was dispatched a second time after E3 (port 5173 held by another project's dev server) was resolved; its first run produced no evidence. T5's commit message was amended once (`883bb80` → `4bd188d`, content identical). Each commit went through `sir-git` on haiku.

**Change surface:** `c9e0489..4bd188d` (merge-base of `main` and `feat/dm-auth-sso` to the branch tip), 6 commits, 60 files changed, 3809 insertions, 23 deletions. The full diff is `git diff c9e0489..4bd188d`. GitHub performs the merge after this gate, so there is no local merged tree to compare.

Builds and tests at the tip, as the reviewers re-ran them: `dotnet build` 0 warnings, 0 errors; `dotnet test src/DMFitness.sln` Unit 32 passed, Integration 48 passed; `npm run lint` and `npm run build` exit 0; `npm test` 39 passed (at T4's review); `npm run test:e2e` 11 passed.

## 4. Advisory findings

Contract gaps: 1

- `src/DMFitness.Client/src/api/client.ts:26`, `src/DMFitness.Client/src/types/auth.ts:1`: new comments cite `contracts/auth-api.openapi.yaml`, a path that exists only under `.sir/sessions/<id>/contracts/`, so a reader cannot follow it; `queryClient.ts:3` and `vite.config.ts:5` carry the same pattern from base (T3 A1, re-measured with `git grep -n "contracts/" feat/dm-auth-sso -- src`: 4 hits).

Correctness risks: 5

- `src/DMFitness.Web/Common/Authentication/SessionCookieEvents.cs:51`, `:132`: a token response with no `expires_in` stores no `expires_at`, and a session without one never refreshes again; unreachable against DM Auth today, whose `ExpiresIn` is a non-nullable `int` (T2 A1, and security review S1 on the same point).
- `SessionCookieEvents.ValidatePrincipal`: two concurrent requests that both find the access token expired both redeem the same rotating refresh token, and nothing serialises them (T2 A2).
- `src/DMFitness.Web/Common/Authentication/AuthenticationServiceCollectionExtensions.cs` (AddOpenIdConnect): no `OnRemoteFailure` handler, so a failed callback such as `access_denied` answers 500 ProblemDetails instead of returning the user to the client (T2 A3).
- `AuthenticationServiceCollectionExtensions.cs:62`, `:87`, `:90`: the session, correlation and nonce cookies use `CookieSecurePolicy.SameAsRequest`, as D6 specifies for local HTTP; production needs `Always` or forwarded headers behind TLS termination (security review S2).
- `src/DMFitness.Web/Common/Authentication/DmAuthSettings.cs`: an `http` authority passes startup validation; the OIDC handler's default `RequireHttpsMetadata` refuses it at runtime instead (security review S3).

Spec routing: 1

- `spec.md` *Not in scope*: server-side session storage and Data Protection key persistence for Azure belong to the deployment session; the *Deploy to Azure* backlog row does not name them.

Test and CI concerns: 3, in `reviews/T3.md` and `reviews/T4.md`.

Cosmetics: 2, in `reviews/T6.md`.

## 5. Metrics

- **userInteractions** · 4: Gate 1, Gate 2, the E3 escalation, and this Gate 3 (counted when presented; the closeout question is part of this gate)
- **escalationsRaised** · 3: E1 at Gate 1, E2 at Gate 2, E3 during implement
- **reviewRounds** · 0: the sum of the per-task rounds in section 3
