# Coverage

<!-- Definition of done: one row per spec.md item. `Item`, `Covering task`, and
     `Gate 2` are written at Gate 2; `End state` is written at Gate 3. -->

| Item | Covering task | Gate 2 | End state |
|---|---|---|---|
| 1. csproj references `DMAuth.AspNetCore` 0.3.0, restored from nuget.org | T1 (C1) | covered | met (T1 C1) |
| 2. The six classes no longer exist | T1 (C2) | covered | met (T1 C2) |
| 3. No reference to the six types in `src/`, `tests/`, `docs/`, `README.md` | T1 (C3) | covered | met (T1 C3) |
| 4. `dotnet build src/DMFitness.sln` 0 warnings, 0 errors | T1 (C5), T2 (C16) | covered | met (T1 C5, T2 C16) |
| 5. `dotnet test src/DMFitness.sln` 0 failures | T1 (C18), T2 (C16) | covered | met (T1 C18, T2 C16) |
| 6. Sessionless request to a protected endpoint answers 401 problem+json, no redirect | T1 (C8) | covered | met (T1 C8) |
| 7. Session cookie is still `DMFitness.Session` | T1 (C6, C10) | covered | met (T1 C6, C10) |
| 8. Outside Development the three cookies are Secure on http | T1 (C11) | covered | met (T1 C11) |
| 9. Failed sign-in callback redirects to the first client origin's root | T1 (C9) | covered | met (T1 C9) |
| 10. `/api/auth/login` returns to an absolute client-origin return URL | T1 (C20 keeps CallbackTests' two return-URL tests unchanged; C18) | covered | met (T1 C18, C20 as amended by A1) |
| 11. Package `/auth/login` and `/auth/logout` not mapped | T1 (C12) | covered | met (T1 C12) |
| 12. Configuration keys unchanged | T1 (C7, C17) | covered | met (T1 C7, C17) |
| 13. Empty DM Auth key fails startup naming the setting | T1 (C27) | covered | met (T1 C27) |
| 14. `http` authority fails startup | T2 (C11) | covered | met (T2 C11) |
| 15. Unreachable refresh answers 503 `The session could not be refreshed.` | T2 (C1) | covered | met (T2 C1) |
| 16. That 503 keeps the cookie | T2 (C2) | covered | met (T2 C2) |
| 17. Next request succeeds with rotated tokens | T2 (C3) | covered | met (T2 C3) |
| 18. `/api/auth/login` answers 503 during the outage | T2 (C4) | covered | met (T2 C4) |
| 19. Logout during the outage answers 204 | T2 (C5) | covered | met (T2 C5) |
| 20. That sign-out deletes the cookie | T2 (C6) | covered | met (T2 C6) |
| 21. That sign-out attempts the revocation | T2 (C7) | covered | met (T2 C7) |
| 22. Sessionless logout answers 401 `Sign-in is required.` | T1 (C14), T2 (C8) | covered | met (T1 C14, T2 C8) |
| 23. Logout without the CSRF header answers 400, revokes nothing | T1 (C16, C19) | covered | met (T1 C16, C19) |
| 24. Old cookie after refresh and sign-out answers 401 | T2 (C9) | covered | met (T2 C9) |
| 25. Old cookie 30 s after a refresh starts a new refresh | T2 (C10) | covered | met (T2 C10) |
| 26. Concurrent requests share one refresh | T1 (C20 keeps the test; C18) | covered | met (T1 C18, C20 as amended by A1) |
| 27. No log entry carries a token or the client secret | T1 (C21, C22, C24) | covered | met (T1 C21, C22, C24) |
| 28. Every changed Auth test changed only for a recorded reason | T1 (C19, C20) | covered | met (T1 C19, C20 as amended by A1) |
| 29. README says the authority must be https | T3 (C1) | covered | met (T3 C1) |
| 30. README's startup-error sentence matches the API | T3 (C2) | covered | met (T3 C2) |
| 31. `deployment.md` §14 names the package's revocation warning prefix | T3 (C3) | covered | met (T3 C3) |
| 32. The three closed backlog rows are removed | orchestrator | uncovered: orchestrator's (Gate 2 D5), no task can own `.sir/backlog.md`'s Gate 3 edit; filled from the diff of `.sir/backlog.md` in the records commit, recorded in `report.md` | met, applied after approval: the Gate 3 backlog edit removed the three rows; `grep -c -e "Replace the hand-written DM Auth sign-in" -e "Keep the session when DM Auth cannot be reached" -e "Make sign-out drop the refresh result" .sir/backlog.md` prints 0 in the main checkout after the edit, and 3 over `git show HEAD:.sir/backlog.md` before it |
| 33. Sign-in, refresh and sign-out round trip against a local DM Auth | orchestrator | uncovered: orchestrator's (Gate 2 D5) human check at Gate 3; setup in `.sir/lessons.md` (local DM Auth from a `git archive` copy with `--Jwt:AccessTokenExpiryMinutes=1`, client on 5174), result recorded in `report.md` | met (decided by human check H1, made by the user against the session worktree's API, `dotnet run --project <worktree>/src/DMFitness.Web`, with DM Auth run from `../dm-auth` on `main`: steps 2-4 passed; step 1's first sign-in landed on DM Auth's own dashboard and a second sign-in returned to DM Fitness, a DM Auth client behaviour carried to the backlog) |

<!-- Contract operations: one row per declared contract operation. `Operation`,
     `Consuming task`, and `Gate 2` are written at Gate 2; `Implementing task`
     and `End state` are written at Gate 3. -->

| Operation | Implementing task | Consuming task | Gate 2 | End state |
|---|---|---|---|---|
| O1 `AuthenticationServiceCollectionExtensions.SessionCookieName` | T1 | T2 (C2) | covered | applied: a constant, not a callable; `AuthenticationServiceCollectionExtensions.cs:68` hands it to the package as `options.SessionCookieName` (base `:71` set `options.Cookie.Name` from it); `git grep -n -w SessionCookieName cd97b92 -- src tests` |
| O2 `POST /api/auth/logout` | T1 | T2 (C5–C9) | covered | called (pre-existing): `src/DMFitness.Client/src/api/authApi.ts:16`, present at `e94d894`; no survivor in the session's own diff, found by the whole-repository search `git grep -n "api/auth/logout" cd97b92 -- src tests` |
| O3 refresh outcome on any request | T1 | T2 (C1–C4, C10) | covered | applied: a rule, not a callable; applied by `services.AddDmAuth(...)` at `AuthenticationServiceCollectionExtensions.cs:61`, registered from `Program.cs:58` |
