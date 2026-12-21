# Session refresh reliability

A signed-in user stays signed in when they come back to DM Fitness after their access token expires, and a cancelled sign-in or a sign-out ends cleanly.

## Context

DM Auth's access token lasts 15 minutes by default. When it has expired, `SessionCookieEvents.ValidatePrincipal` refreshes it once per request. Returning to the Exercises tab sends two requests together, so both redeem the same refresh token. DM Auth treats the second redemption as reuse and revokes the whole token family, and the losing request deletes the session cookie. The user is signed out. This was established by reading the code, not reproduced in a running app.

Three smaller defects sit in the same code:

- A session with no readable `expires_at` never refreshes.
- A cancelled or failed sign-in answers 500.
- Sign-out asks DM Auth to revoke the refresh token without the client's credentials, so DM Auth refuses.

The fix goes into DM Fitness now, not into the `DMAuth.AspNetCore` package first (E1, answered at Gate 1).

## Definition of done

1. Two concurrent requests that carry the same expired session send one `refresh_token` grant to DM Auth, and both answer 200.
2. A request that still carries the old cookie within 30 seconds after the refresh completed answers 200 with no second `refresh_token` grant, and its response sets a session cookie holding the rotated tokens.
3. When the request that started a refresh is aborted, another request waiting on the same refresh still answers 200, and DM Auth receives one `refresh_token` grant.
4. A shared refresh result is dropped from memory 30 seconds after the refresh completed, without needing another request to trigger it. A failed refresh is dropped as soon as it completes.
5. No log entry written during a refresh, a sign-out or a failed sign-in contains an access token, a refresh token or the client secret.
6. A session whose `expires_at` is missing or unparsable is refreshed on its next request.
7. After a refresh whose response has no `expires_in`, the session holds an `expires_at` 5 minutes after the refresh: a request before that moment sends no refresh, and the first request after it sends one.
8. A sign-in callback carrying `error=access_denied` answers a redirect to `http://localhost:5173/`, the first configured client origin's root. Any other failed callback, such as one whose state is not valid, answers the same redirect. Each one is logged as a warning.
9. The revocation request that sign-out sends to DM Auth carries `client_id` and `client_secret` with the token.
10. Section 14 of `docs/deployment.md` no longer says that DM Auth refuses the revocation or that the refresh token stays valid after sign-out, and still says that signing out does not end the DM Auth session. In section 11.4, the row on a wrong client secret describes what the user now sees: DM Auth accepts them, then the browser is back on DM Fitness, signed out, with no error page.
11. `dotnet build src/DMFitness.sln` reports 0 warnings and 0 errors, and `dotnet test src/DMFitness.sln` passes.
12. In `.sir/backlog.md` the three rows on `expires_at`, concurrent refreshes and `OnRemoteFailure` are removed. The row on adopting `DMAuth.AspNetCore` is reworded: the revocation gap is closed, the `OnRemoteFailure` redirect must be kept, and the package needs the shared refresh and the `expires_at` fix before it can replace this code. A row is added for the session that ends when DM Auth is unreachable during a refresh.
13. Human check: with DM Fitness running against a local DM Auth started with `Jwt__AccessTokenExpiryMinutes=1`, sign in, open Exercises, switch to another tab for more than a minute and come back. The exercise list stays on screen and the header still shows the user's name, not **Sign in**.
14. Human check: with the same setup and a user who has not given DM Fitness consent (remove DM Fitness on DM Auth's **Connected apps** page, then sign out of DM Fitness), select **Sign in** and deny on DM Auth's consent page. The browser lands on the DM Fitness home page, signed out, with no error page.

## Scope

The API's sign-in code in `src/DMFitness.Web/Common/Authentication/`, its integration tests, and two places in `docs/deployment.md` that this change makes false: section 14 and one table row in section 11.4.

### Not in scope

- Keeping the session when DM Auth is unreachable during a refresh. It still ends, as today; item 12 adds the backlog row.
- Client changes, including an error message after a failed sign-in.
- Database changes.
- Adopting the `DMAuth.AspNetCore` package, or any change in `../dm-auth`.
- Sharing refreshes between API instances. One instance runs on `vm-shared`.

## Assumptions

| Question | Answer | Rung | Evidence |
|---|---|---|---|
| How long is a completed refresh shared? | 30 seconds from the moment it completed. | 3, web search | Okta's default grace period for a rotated refresh token is 30 seconds, https://developer.okta.com/docs/guides/refresh-tokens/main |
| Which token does the shared refresh run under? | None of the requests' tokens. Each request waits under its own `RequestAborted`. Each call to DM Auth is bounded by the 10-second timeout of the "DmAuth" HTTP client. | 1, repo | `src/DMFitness.Web/Common/Authentication/AuthenticationServiceCollectionExtensions.cs:19` |
| What identifies a shared refresh? | A SHA-256 hash of the refresh token, so the spent token is not kept. The result, which holds the new tokens, is kept for the 30 seconds. | 4, assumption | Reasoning: the discussion asks that refresh tokens not be kept in memory longer than the sharing time |
| Is a failed refresh shared? | With requests already waiting on it, yes. It is not kept afterwards, so a later request tries again. | 4, assumption | Reasoning: keeping a failure would end sessions that a retry could save |
| When does a refreshed session expire? | At a time fixed once, when the refresh completed, so a late request that reuses the result does not extend it. | 1, repo | `src/DMFitness.Web/Common/Authentication/SessionCookieEvents.cs` computes it per request today |
| What lifetime applies when `expires_in` is absent or not an integer? | 5 minutes. It is shorter than DM Auth's 15-minute default, so a wrong guess costs one extra refresh. DM Auth always sends the field. | 4, assumption | `../dm-auth/src/DMAuth.Web/appsettings.json:15` |
| Which failed sign-ins redirect to the client? | All of them, not only `access_denied`. The user cannot act on a 500 page. The failure is logged as a warning, because it no longer reaches the global exception handler. | 4, assumption | `src/DMFitness.Web/Common/Errors/GlobalExceptionHandler.cs` logs it today |
| Can the redirect start a sign-in loop? | No. The client's home page does not require sign-in. | 1, repo | `src/DMFitness.Client/src/router.tsx` |
| Can a request in flight during sign-out bring the session back? | Yes, as today. This session does not change it. | 4, assumption | Reasoning: the cookie is the whole session, and no server-side record can end it |

## Contracts

None. One task owns both sides of every interface.

## Notes for the implementer

Added after Gate 2 from the architect's trial. They change no requirement.

- Start `FakeTimeProvider` at the real current time. With its default start, the year 2000, the trial's sign-ins left no usable session.
- The authentication sources, the DM Auth stub, the integration test project file and `docs/deployment.md` use CRLF line endings in the worktree.
- Criterion 6 needs a way to observe whether a result is still held. The design is open.
- Run the full suite as the four parallel parts criterion 31 names, after one build. Do not build twice at once in this worktree, because the projects share `bin/` and `obj/`.

## Open questions

None. The user settled two at Gate 2:

- The tests use Microsoft's `Microsoft.Extensions.TimeProvider.Testing` 10.11.1, in the integration test project only (E2).
- The user makes the two human checks (items 13 and 14) at Gate 3, before the pull request opens.
