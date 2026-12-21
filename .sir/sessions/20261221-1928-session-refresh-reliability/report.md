sir-sdlc 1.0.62 — Gate 3 report — 20261221-1928-session-refresh-reliability

## 1. Decisions needed

**D1:** Signing out does not drop a refresh result that is still being shared. For up to 30 seconds after a refresh, an old session cookie sent after sign-out can bring the session back (`SharedTokenRefresher.cs:108`, `AuthEndpoints.cs:143`). `spec.md:58` says this case stays as it is today; the 30-second sharing makes it wider. This was found by reading the code and has not been reproduced in a test. What should happen?

- **Accept it here and add a backlog row** ← *recommended*: it needs the old cookie and a sign-out within 30 seconds of a refresh. Someone who copied the current cookie before sign-out already keeps access until the access token expires, before and after this change, so the fix would close the smaller of the two gaps.
- **Fix it now**: sign-out drops the held result before the revocation, with an integration test. `AuthEndpoints.cs` is outside the files you signed off for T1, so it changes the manifest and adds a revision round.

## 2. Acceptance criteria

- **T1** · backend · 32 criteria · 32 met

**Criteria that rest on a demonstration**, 20 criteria in 20 rows, all `reviewer-reproduced`:

- **T1-1** · met · `reviewer-reproduced`: concurrent requests. `Auth/RefreshTests.cs:104`; on base the second request answers 401 and the stub gets 2 grants.
- **T1-2** · met · `reviewer-reproduced`: in-flight sharing. `Auth/SharedTokenRefresherTests.cs:14` fails when only completed refreshes are shared.
- **T1-3** · met · `reviewer-reproduced`: late request. `Auth/RefreshTests.cs:152`; on base the late request answers 401 and the stub gets 2 grants.
- **T1-4** · met · `reviewer-reproduced`: fixed expiry. `Auth/RefreshTests.cs:200` fails when `SessionCookieEvents.cs:98` computes the expiry from the late request's time.
- **T1-5** · met · `reviewer-reproduced`: aborted starter. `Auth/RefreshTests.cs:245` is red on base, and also fails if the shared refresh runs under the starter's token.
- **T1-6** · met · `reviewer-reproduced`: dropped after 30 seconds. `Auth/SharedTokenRefresherTests.cs:55` finds 1 held instead of 0 at 30 s when the drop waits for the next ask.
- **T1-7** · met · `reviewer-reproduced`: refused refresh not kept. `Auth/RefreshTests.cs:301` fails when the drop at `SharedTokenRefresher.cs:104` is replaced by a hold.
- **T1-8** · met · `reviewer-reproduced`: throwing refresh not kept. `Auth/RefreshTests.cs:343` throws an `IOException`, and fails when the drop at `SharedTokenRefresher.cs:120` is replaced by a hold.
- **T1-12** · met · `reviewer-reproduced`: refresh logs. `Auth/LogSecrecyTests.cs:21` fails with the refresh token in the refused warning, and also with an issued access token logged at Trace.
- **T1-13** · met · `reviewer-reproduced`: sign-out logs. `Auth/LogSecrecyTests.cs:75` fails with the client secret in the revocation warning.
- **T1-14** · met · `reviewer-reproduced`: failed sign-in logs. `Auth/LogSecrecyTests.cs:120` fails with the client secret in the sign-in warning.
- **T1-15** · met · `reviewer-reproduced`: missing `expires_at`. `Auth/RefreshTests.cs:387` (null case); base sends 0 grants.
- **T1-16** · met · `reviewer-reproduced`: unparsable `expires_at`. Same theory, `"not a date"` case; base sends 0 grants.
- **T1-17** · met · `reviewer-reproduced`: no `expires_in`. `Auth/RefreshTests.cs:421` checks the saved expiry, 299 s and 300 s; base saves no expiry and sends no second grant.
- **T1-18** · met · `reviewer-reproduced`: non-integer `expires_in`. `Auth/RefreshTests.cs:476`; base saves no expiry.
- **T1-19** · met · `reviewer-reproduced`: denied sign-in. `Auth/CallbackTests.cs:68`; base answers 500.
- **T1-20** · met · `reviewer-reproduced`: other failed sign-in. `Auth/CallbackTests.cs:90`; base answers 500.
- **T1-21** · met · `reviewer-reproduced`: failed sign-in warning. `Auth/CallbackTests.cs:108` and `:134` are red on base (Error, not Warning), and a probe showed the logged exceptions are the real `access_denied` and invalid-state failures.
- **T1-22** · met · `reviewer-reproduced`: revocation credentials. `Auth/LogoutTests.cs:39`; the base form lacks `client_id` and `client_secret`.
- **T1-23** · met · `reviewer-reproduced`: stub redeems once and rotates tokens. `Common/DmAuthStubTests.cs:12` and `:34` each fail under the matching stub defect.

Every criterion's verdict and evidence is in `reviews/T1.md`.

**Coverage**, as mapped at Gate 2 and checked at Gate 3: 11 of the 14 definition-of-done items were covered by T1 and are met. No contracts, so no contract operations. The other 3 were uncovered at Gate 2:

- **Item 12**, the backlog edits · the orchestrator's own row · applied after approval.
- **Item 13**, still signed in after returning to Exercises · routed to a person at Gate 2 · decided by human check H1.
- **Item 14**, denying consent lands on the home page · routed to a person at Gate 2 · decided by human check H2.

**Limits:** the client commands could not run in the session worktree, where the client's packages are not installed. This session changes no client file.

- `npm run build`: `'tsc' is not recognized as an internal or external command,`
- `npm run lint`: `'eslint' is not recognized as an internal or external command,`
- `npm test`: `'vitest' is not recognized as an internal or external command,`
- `npm run test:e2e`: `'playwright' is not recognized as an internal or external command,`

**Human checks:** 2, the same 2 that Gate 1 listed. No human check is open in the backlog.

**What they touch:** your local `DMFitness` and `DMAuth` databases on `localhost\Dev`. H1 and H2 sign you in and out, and H2 removes and does not restore DM Fitness's consent for your user.

**Set up, once for both checks:**

1. In `C:\Users\dmarq\Development\Repos\dm-fitness`, apply the one pending migration. Your local database lacks the `DataProtectionKeys` table, and sign-in answers 500 without it. The migration only adds that table: `dotnet ef database update --project src/DMFitness.Infrastructure --startup-project src/DMFitness.Infrastructure --connection "Server=localhost\Dev;Database=DMFitness;Trusted_Connection=True;TrustServerCertificate=True"`
2. Start DM Auth with 1-minute access tokens, in its own terminal. This is a copy of its `main`, because the `dm-auth` checkout holds another session's uncommitted work: `dotnet run --project C:/Users/dmarq/AppData/Local/Temp/claude/s/900348670938/scratchpad/sir/20261221-1928-session-refresh-reliability/dm-auth/src/DMAuth.Web --launch-profile https -- --Jwt:AccessTokenExpiryMinutes=1 --Client:BaseUrl=http://localhost:5174 --Cors:AllowedOrigins:0=http://localhost:5174`
3. Start DM Auth's client, in its own terminal: `npm.cmd --prefix C:/Users/dmarq/Development/Repos/dm-auth/src/DMAuth.Client run dev -- --port 5174 --strictPort`
4. Start the DM Fitness API from the session worktree, in its own terminal: `dotnet run --project C:/Users/dmarq/Development/Repos/dm-fitness/.claude-worktrees/20261221-1928-session-refresh-reliability/src/DMFitness.Web`
5. Start the DM Fitness client from the main checkout, in its own terminal; its files are the same on both branches: `npm.cmd --prefix C:/Users/dmarq/Development/Repos/dm-fitness/src/DMFitness.Client run dev`

Commands 2 to 4 were started and answered before this report was written, 2 and 4 with `--no-build` after a build. Commands 1 and 5 were read from the README, not run.

**H1 · Still signed in after the token expires:**

1. Open `http://localhost:5173`, select **Sign in** and sign in at DM Auth.
2. Select **Exercises** and wait for the list.
3. Switch to another browser tab for at least 70 seconds, then come back.
4. *Pass:* the list stays on screen and the header still shows your name. *Fail:* the header shows **Sign in**, or you are sent to DM Auth.

**H2 · Denying consent lands on the home page:**

1. Open `http://localhost:5174/connected-apps`, sign in if asked, and select **Revoke** on DM Fitness.
2. Back on `http://localhost:5173`, select **Sign out**, then **Sign in**.
3. On DM Auth's consent page, select **Deny**.
4. *Pass:* the browser lands on `http://localhost:5173/` with **Sign in** in the header and no error page. *Fail:* an error page or a page of JSON.

**Stop all four servers with Ctrl+C before you answer the approval**, because the worktree is removed after the merge and the API holds its folder open. To repeat a check after the merge, use the same commands with `C:/Users/dmarq/Development/Repos/dm-fitness/src/DMFitness.Web` in step 4.

## 3. What ran

- **T1** · sir-backend-engineer, then sir-reviewer · backend · opus / opus · 1 review · 0 rounds · 0 redispatches · 76c1aba

**Change surface:** `bb4fb86..76c1aba`, 1 commit, 20 files changed, 1707 insertions, 89 deletions. `git diff bb4fb86..76c1aba` shows it in full. GitHub performs the merge after this gate, so there is no local merge to compare it with.

## 4. Advisory findings

**Correctness risks: 2**

- `SessionCookieEvents.cs:65`: a session with no refresh token and no readable `expires_at` now ends with 401, where base let it through. No criterion covers it, and the log line at `:74` then says the access token expired, which is not known in that case.
- `SharedTokenRefresher.cs:116`: the shared refresh's Error entry has no trace identifier, which backend conventions section 8 asks for. Requests still waiting are logged with theirs, so the gap matters only when every waiting request was aborted.

**Test and CI concerns: 1**, in `reviews/T1.md`.

**Cosmetics: 1**, in `reviews/T1.md`.

## 5. Metrics

Final for the session: the push question is part of this gate.

- **userInteractions:** 3
- **escalationsRaised:** 2
- **reviewRounds:** 0
