# Session refresh reliability

A signed-in user stays signed in when they come back to DM Fitness after their access token expires,
and a cancelled sign-in or a sign-out ends cleanly.

## Context

- Request: "We are getting DM Fitness ready for user adoption/clearing backlog items. Grab the next
  unit of work." This work was chosen ahead of custom exercises (`.sir/backlog.md:8`), the next
  roadmap feature, because it is a defect in the live app. Custom exercises is the proposed next session.
- Backlog line numbers below are read at `bb4fb86`. DM Auth (`../dm-auth`) is read at `b6f75de`.
- The defect was established by reading the code. It was not reproduced in a running app.
  - DM Auth's access token lasts 15 minutes by default (`../dm-auth/src/DMAuth.Web/appsettings.json:15`).
    The value on the production server was not checked.
  - `AuthProvider.tsx:19` and `ExercisesPage.tsx:75` each run a query with TanStack Query's default
    stale time and refetch-on-focus, so returning to the Exercises tab sends both requests together.
  - `SessionCookieEvents.ValidatePrincipal` (`SessionCookieEvents.cs:49`) refreshes per request, so both
    requests redeem the same refresh token.
  - DM Auth answers a reused refresh token by revoking its whole family, for a token that is already
    revoked (`RotateTokenHandler.cs:76`) and for the loser of two simultaneous saves (`:138`). The
    revocation is at `:174`.
  - The losing request then rejects the principal and deletes the cookie (`SessionCookieEvents.cs:83-84`).
- The `DMAuth.AspNetCore` package in `../dm-auth` has no shared refresh, no `OnRemoteFailure` handler,
  but does send the client credentials with a revocation (`Internal/DmAuthTokenClient.cs:144`).
- Existing coverage: `tests/DMFitness.Tests.Integration/Auth/RefreshTests.cs`, `LogoutTests.cs` and
  `CallbackTests.cs`, over the stub `tests/DMFitness.Tests.Integration/Common/DmAuthStub.cs`. The stub always
  answers a refresh with `expires_in` 3600 and does not model reuse detection.
- Closeout: PR mode, `gh` ready, no `CLAUDE.md` override. Auto-memory overrides the PR closeout at
  `memory/conventions-must-match-best-practice.md:18`; this session follows the plugin. Reword or remove that note.

## Decisions

- Track: Standard. Branch: `fix/session-refresh-reliability`. Confirmed at Gate 1.
- **E1, asked at Gate 1 (reason: ambiguous).** Where should the refresh fixes go, given that backlog
  line 30 plans to replace this code with the `DMAuth.AspNetCore` package? Options, in rank order:
  1. Fix it in DM Fitness now (recommended): one pull request gets the fix to production, and the tests
     stay useful as the check for the later move. Evidence: repo, `.sir/backlog.md`,
     `src/DMFitness.Web/Common/Authentication/SessionCookieEvents.cs`.
  2. Fix the package first, then adopt it here: nothing is written twice, but it needs a dm-auth session
     and a package release first. Evidence: repo, `../dm-auth/src/DMAuth.AspNetCore/Internal/DmAuthCookieEvents.cs`.

  Answer: fix it in DM Fitness now.
- Work item 1 (backlog line 18): concurrent requests that find the same session's access token expired
  share one refresh. Check: an integration test sends two concurrent requests with an expired token and
  asserts one `refresh_token` call at `DmAuthStub` and two 200s.
- Work item 1 also covers a request that arrives just after the refresh, still carrying the old cookie: it
  gets the same result for a short time instead of redeeming the spent token. The spec sets the duration.
- The shared refresh is held in the API's memory, because one API instance runs on `vm-shared`.
- For the spec to settle: today the refresh uses the request's own `RequestAborted`
  (`SessionCookieEvents.cs:75`). A shared refresh must not fail for every waiter because the request that
  started it was aborted.
- For the spec to settle: refresh tokens must not be logged or kept in memory longer than the short
  sharing time.
- Work item 2 (backlog line 17): a missing or unparsable `expires_at` counts as expired, and a refresh
  always stores an `expires_at`, even when the token response has no `expires_in`. Check: an integration
  test whose stub response omits `expires_in` asserts that the next request after expiry refreshes. The
  spec sets the lifetime to assume when `expires_in` is absent.
- Work item 3 (backlog line 19): an `OnRemoteFailure` handler sends a cancelled or failed sign-in to the
  first configured client origin's root. `ReturnUrlPolicy.Resolve` already gives that URL when it has no
  allowed return URL (`ReturnUrlPolicy.cs:36-38`). Check: a callback with `error=access_denied` answers a
  redirect to `http://localhost:5173/`. The client shows no error message.
- Work item 4 (the revocation part of backlog line 30): `DmAuthTokenClient.RevokeAsync`
  (`DmAuthTokenClient.cs:115`) sends the client id and secret with the token. Check: an integration test
  asserts both on the revocation request. Section 14 of `docs/deployment.md` drops that gap and keeps its
  note that signing out does not end the DM Auth session.
- Out of scope: when DM Auth is unreachable during a refresh, the session still ends, as today
  (`DmAuthTokenClient.cs:89-97`). Add a backlog row for it at Gate 3.
- Out of scope: client changes, database changes, and adopting the package.
- At Gate 3, backlog lines 17, 18 and 19 close. Line 30 stays open and is reworded: the revocation gap is
  done, `OnRemoteFailure` is done here and must be kept, and the package needs the shared refresh and the
  `expires_at` fix before it can replace this code.
- Human checks, 2, against a local DM Auth started with `Jwt:AccessTokenExpiryMinutes=1`: the user is still
  signed in after returning to the Exercises tab once the token has expired, and cancelling at DM Auth
  lands on the DM Fitness home page.
