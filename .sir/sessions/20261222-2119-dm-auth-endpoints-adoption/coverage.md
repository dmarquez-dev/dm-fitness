# Coverage

<!-- Definition of done: one row per spec.md item. `Item`, `Covering task`, and
     `Gate 2` are written at Gate 2; `End state` is written at Gate 3.

     Every `|` inside a cell is written `\|` — an evidence cell naming a
     `grep ... | wc -l` otherwise splits the row. After writing, mask every
     `\|` and then check that each data row's field count equals the
     header's: a count that splits on raw bytes counts the escape too and
     rejects a row that renders correctly. -->

| Item | Covering task | Gate 2 | End state |
|---|---|---|---|
| 1. The Web project references `DMAuth.AspNetCore` 0.4.0, restored from nuget.org with no local package source | T1 (C1, C2, C3) | covered | met (T1 C1-C3 met, `reviews/T1.md`) |
| 2. `GET /api/auth/login` and `POST /api/auth/logout` are the package's, mapped by one `MapDmAuthEndpoints` call on `MapGroup("/api")`; the URLs do not change | T1 (C6, C25) | covered | met (T1 C6, C25 met) |
| 3. Both operations keep the OpenAPI tag `Auth` | T1 (C7) | covered | met (T1 C7 met) |
| 4. `AllowedReturnOrigins` is set from `Cors:AllowedOrigins`, and a return URL on a client origin is honoured | T1 (C8) | covered | met (T1 C8 met) |
| 5. A client origin with a trailing slash fails startup with an error naming `AllowedReturnOrigins` | T1 (C9) | covered | met (T1 C9 met) |
| 6. A failed sign-in callback still redirects to the first client origin followed by `/`, computed without `ReturnUrlPolicy` | T1 (C10, C11) | covered | met (T1 C10, C11 met) |
| 7. A missing, off-origin, protocol-relative or non-http return URL lands on the API's `/`; a local one on that path of the API | T1 (C12, C13) | covered | met (T1 C12, C13 met) |
| 8. `ReturnUrlPolicy`, `LoginAsync` and `LogoutAsync` no longer exist, and `GET /api/auth/me` remains | T1 (C4, C5) | covered | met (T1 C4, C5 met) |
| 9. `POST /api/auth/logout` with no session answers 401 with no body, and the client rejects it as an `ApiError` with status 401 | T1 (C14); T2 (F6) | covered | met (T1 C14, T2 F6 met) |
| 10. Every POST, PUT, PATCH and DELETE without exactly one `X-Requested-With: XMLHttpRequest` answers 400 ProblemDetails before authentication, and `X-CSRF: 1` alone no longer passes | T1 (C15-C20) | covered | met (T1 C15-C20 met) |
| 11. No C# source or test names `X-CSRF` except the test that proves it is refused | T1 (C22) | covered | met (T1 C22 met) |
| 12. The CORS policy allows `Content-Type` and `X-Requested-With` | T1 (C21); T2 (F8) | covered | met (T1 C21, T2 F8 met; F8 is checked by no test, per the criterion) |
| 13. The client sends `X-Requested-With: XMLHttpRequest` on every non-GET request and on no GET, and no client file names `X-CSRF` | T2 (F1-F4, F7, F9) | covered | met (T2 F1-F4, F7, F9 met) |
| 14. The client's comment on the header states the new rule and cites no session contract path | T2 (F5, F16) | covered | met (T2 F5, F16 met) |
| 15. The client's auth URLs do not change | T2 (F10) | covered | met (T2 F10 met) |
| 16. `dotnet build src/DMFitness.sln` reports 0 warnings and 0 errors, and `dotnet test src/DMFitness.sln` passes 72 unit and 141 integration tests with 0 failed | T1 (C23-C25) | covered | met (T1 C23-C25 met: 0 warnings, 0 errors; unit 72 passed, integration 141 passed) |
| 17. `npm test`, `npm run lint`, `npm run build` and `npm run test:e2e` pass in `src/DMFitness.Client` | T2 (F11-F14) | covered; T2 runs `npm ci` in the worktree's `src/DMFitness.Client` (Gate 2 D2: allowed) | met (T2 F11-F14 met; re-probed at Gate 3 at `34dd86f`: 74 tests passed, lint exit 0, build exit 0, e2e 29 passed) |
| 18. Every changed test is changed for a behaviour or name change, recorded per test | T1 (C26); T2 (F15) | covered | met (T1 C26, T2 F15 met) |
| 19. `docs/deployment.md` says that a client origin with a trailing slash stops the API with an error naming `AllowedReturnOrigins`; README.md and section 14 are unchanged | T3 (D1-D6) | covered | met (T3 D1-D6 met) |
| 20. No changed file cites a session record | T1 (C28); T2 (F16); T3 (D7) | covered | met (T1 C28, T2 F16, T3 D7 met) |
| 21. `.sir/backlog.md` gains one row per package shortcoming, each naming the change in `../dm-auth` | orchestrator | uncovered: orchestrator, from the rows appended at Gate 3, quoted in the report (Gate 2 D3: orchestrator fills) | met after approval: 8 rows (a)-(h) appended to `.sir/backlog.md`, each naming the change in `../dm-auth`, as quoted in `report.md`; row (c) also carries the T1 contract gap (dropped operationIds) by Gate 3's carry answer |
| 22. Backlog rows 16, 22 and 27 are reworded to match the new code, and row 28 stays as written | orchestrator | uncovered: orchestrator, from the edited rows at Gate 3, quoted in the report (Gate 2 D3: orchestrator fills) | met after approval: rows 16 (trimmed to the three comments still open), 22 (the package's `DmAuthLogoutEndpoint` as the logout to extend) and 27 (logout 401 with no body) rewritten as `report.md` describes; row 28 unchanged |
| 23. Row 29 is removed if H1's first sign-in returns to DM Fitness, and kept otherwise | orchestrator | uncovered: orchestrator, from H1's step 1 result at Gate 3 (Gate 2 D3: orchestrator fills) | met (human check H1: the first Sign in returned to DM Fitness, so row 29 was removed) |
| 24. No file in `../dm-auth` is written | orchestrator | uncovered: orchestrator, from `git -C ../dm-auth status --short` (empty) and `git -C ../dm-auth rev-parse --short HEAD` (`01ec493`) run at Gate 3, recorded in this file (Gate 2 D3: orchestrator fills) | met (orchestrator's own row, evidence approved at Gate 2: at 2026-12-22T22:45Z `git -C ../dm-auth status --short` printed nothing and `git -C ../dm-auth rev-parse --short HEAD` printed `01ec493`) |
| 25. H1: against a local DM Auth from `main`, signed out of DM Auth, one sign-in from DM Fitness lands back on it; after the 1-minute access token expires, a reload stays signed in; **Sign out** answers 204 | orchestrator (human check) | uncovered: orchestrator, from the user's observation at Gate 3, recorded in the report (Gate 2 D3: orchestrator fills) | met (human check H1, answered "All passed" at Gate 3: one Sign in returned to DM Fitness, a reload after the 1-minute access token stayed signed in, Sign out answered 204; DM Auth API from `main` at `01ec493` unpacked in scratch, its client from `../dm-auth/src/DMAuth.Client`, DM Fitness API and client from the session worktree at `34dd86f`) |

<!-- Contract operations: one row per declared contract operation. `Operation`,
     `Consuming task`, and `Gate 2` are written at Gate 2; `Implementing task`
     and `End state` are written at Gate 3. -->

| Operation | Implementing task | Consuming task | Gate 2 | End state |
|---|---|---|---|---|
| O1 anti-forgery header (`CsrfHeaderMiddleware.HeaderName`, `HeaderValue`) | T1 (`CsrfHeaderMiddleware.cs`) | T2 (`client.ts`; F2-F4, F7) | covered | applied: a rule, enforced by the comparison at `CsrfHeaderMiddleware.cs:46` and sent as the literal at `client.ts:27`; `HeaderName` is also called (pre-existing) at `Program.cs:81`, found by the whole-repository fallback (`git grep -nw -e HeaderName -e HeaderValue` at `34dd86f`; the same search finds the known consumer `Program.cs:81` at `bc1e63c`) |
| O2 CORS allowed request headers | T1 (through O1's constant) | T2 (`tests/e2e/fixtures/api.ts`; F8, which no test discriminates) | covered | applied: a rule, applied by `Program.cs:81` (`WithHeaders(HeaderNames.ContentType, CsrfHeaderMiddleware.HeaderName)`, unchanged text) and mirrored by `fixtures/api.ts:28` |
| O3 sign-in and sign-out endpoints (`MapDmAuthEndpoints` on `/api`) | T1 maps it; defined in the package `DMAuth.AspNetCore` | T2 (`authApi.test.ts`; F6) | covered | called: `AuthEndpoints.cs:30`, absent at `bc1e63c`; `MapAuthEndpoints` reaches it from `Program.cs:118` (pre-existing) |
