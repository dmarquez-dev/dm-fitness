# DM Auth endpoints adoption

Move DM Fitness to `DMAuth.AspNetCore` 0.4.0 and let the package's own `GET /auth/login` and `POST /auth/logout` replace the app's sign-in and sign-out handlers, at the same `/api/auth/...` URLs, with every package shortcoming found on the way written down.

## Context

DM Fitness signs in through `DMAuth.AspNetCore` 0.3.0 but still maps its own `GET /api/auth/login` (with its own `ReturnUrlPolicy`) and `POST /api/auth/logout` in `src/DMFitness.Web/Features/Auth/AuthEndpoints.cs`. DM Auth released 0.4.0 for this app: its login endpoint honours an absolute return URL on an origin listed in the new `AllowedReturnOrigins` option. Mapping the package's endpoints on `MapGroup("/api")` keeps the URLs the client already uses.

The package's logout requires `X-Requested-With: XMLHttpRequest`, while the app's `CsrfHeaderMiddleware` requires `X-CSRF: 1`. At Gate 1 (E1) the user chose to switch the app-wide guard to `X-Requested-With: XMLHttpRequest`: the middleware keeps answering 400 ProblemDetails before authentication, the CORS policy allows the new header (`Program.cs:81` already reads it from the middleware's constant), and the client sends it on every non-GET request.

Two behaviours change, both accepted at Gate 1 and recorded as package shortcomings. A logout without a session answers 401 with no body, where the app answered ProblemDetails. A missing or refused return URL lands on the API's own `/`, where the app landed on the first client origin. The client only checks that sign-out failed and always passes an absolute return URL on its own origin. The full set of Gate 1 decisions is in `discussion.md`.

## Definition of done

1. `src/DMFitness.Web/DMFitness.Web.csproj` references `DMAuth.AspNetCore` 0.4.0, restored from nuget.org with no local package source.
2. `GET /api/auth/login` and `POST /api/auth/logout` are the package's, mapped by one `MapDmAuthEndpoints` call on `MapGroup("/api")`; the URLs do not change.
3. Both operations keep the OpenAPI tag `Auth`.
4. `AllowedReturnOrigins` is set from `Cors:AllowedOrigins`, and a return URL on a client origin is honoured.
5. A client origin with a trailing slash fails startup with an error naming `AllowedReturnOrigins`.
6. A failed sign-in callback still redirects to the first client origin followed by `/`, computed without `ReturnUrlPolicy`.
7. A missing, off-origin, protocol-relative or non-http return URL lands on the API's `/`; a local one lands on that path of the API.
8. `ReturnUrlPolicy`, `LoginAsync` and `LogoutAsync` no longer exist, and `GET /api/auth/me` remains.
9. `POST /api/auth/logout` with no session answers 401 with no body, and the client rejects it as an `ApiError` with status 401.
10. Every POST, PUT, PATCH and DELETE without exactly one `X-Requested-With: XMLHttpRequest` answers 400 ProblemDetails before authentication, and `X-CSRF: 1` alone no longer passes.
11. No C# source or test names `X-CSRF` except the test that proves it is refused.
12. The CORS policy allows `Content-Type` and `X-Requested-With`.
13. The client sends `X-Requested-With: XMLHttpRequest` on every non-GET request and on no GET, and no client file names `X-CSRF`.
14. The client's comment on the header states the new rule and cites no session contract path.
15. The client's auth URLs do not change.
16. `dotnet build src/DMFitness.sln` reports 0 warnings and 0 errors, and `dotnet test src/DMFitness.sln` passes 72 unit and 141 integration tests with 0 failed.
17. `npm test`, `npm run lint`, `npm run build` and `npm run test:e2e` pass in `src/DMFitness.Client`.
18. Every changed test is changed for a behaviour or name change, recorded per test.
19. `docs/deployment.md` says that a client origin with a trailing slash stops the API with an error naming `AllowedReturnOrigins`; README.md and section 14 are unchanged.
20. No changed file cites a session record.
21. `.sir/backlog.md` gains one row per package shortcoming, each naming the change in `../dm-auth`: (a) the logout's 401 has no body and its 400 is `{message}`, not ProblemDetails; (b) the login falls back to the app's own `/`, and honours a local return URL on the API's origin, with no setting for a default return URL; (c) the mapped endpoints carry no OpenAPI name, summary or response types, and are tagged with internal type names unless the app tags them; (d) no current-user endpoint; (e) `AllowedReturnOrigins` and the CORS policy are configured separately, and the origin check is internal, so an app cannot apply it to its CORS list; (f) the `XMLHttpRequest` value is a private constant, so an app copies the literal; (g) the validator's error names the option `AllowedReturnOrigins`, not the configuration key the app read; (h) neither handler takes a `CancellationToken`.
22. Backlog rows 16, 22 and 27 are reworded to match the new code, and row 28 stays as written.
23. Row 29 is removed if H1's first sign-in returns to DM Fitness, and kept otherwise.
24. No file in `../dm-auth` is written.
25. H1 (human check): DM Auth runs from `main` (with `ddb4b21`) with 1-minute access tokens and its client on port 5174, as in `.sir/lessons.md`; signed out of DM Auth, one **Sign in** from DM Fitness lands back on DM Fitness; after the access token expires, reloading the account page still shows the user; **Sign out** answers 204 and the header shows **Sign in** again.

## Scope

The API's package reference, the sign-in and sign-out mapping, the return-URL and failure-redirect settings, the anti-forgery middleware's header, the integration tests that exercise them, the client's request header and the tests and e2e fixtures that check it, and the two `docs/deployment.md` tables that cover client origins and startup errors.

### Not in scope

- Any file in `../dm-auth`. What the package should do differently goes to `.sir/backlog.md` (item 21).
- A local package source: the package comes from nuget.org (T1 C2, C3).
- `Program.cs`, `ClientOrigins.cs`, `authApi.ts`, `AppHeader.tsx` and `types/auth.ts`, which do not change: the CORS policy follows the middleware's constant, and the client's URLs stay the same.
- The other three client comments that backlog row 16 names (`queryClient.ts`, `types/auth.ts`, `vite.config.ts`); row 16 keeps them.
- Backlog rows 22, 27 and 28's work. 0.4.0 changes none of them.

## Assumptions

| Question | Answer | Rung | Evidence |
|---|---|---|---|
| Does 0.4.0 restore from nuget.org? | Yes, since 22:15:19Z. It was pushed at 21:19:50Z and was still unlisted at 21:57Z, so Gate 2 (E2) chose to freeze only once it restores; a scratch project's `dotnet add package DMAuth.AspNetCore --version 0.4.0 --source https://api.nuget.org/v3/index.json` then printed `Installed DMAuth.AspNetCore 0.4.0 from https://api.nuget.org/v3/index.json` | 1 (measured) | dm-auth run 51171955157 log; `https://api.nuget.org/v3-flatcontainer/dmauth.aspnetcore/index.json`; scratch restore |
| What were the architect's measurements built against? | A 0.4.0 package packed in scratch from `../dm-auth` at `01ec493`, restored through a scratch-only package cache; the deliverable has no local source | 1 (measured) | architect's scratch build |
| Where are the package's endpoints mapped? | Inside `AuthEndpoints.MapAuthEndpoints`, on `MapGroup("/api")`; `Program.cs` keeps calling `app.MapAuthEndpoints()` | 2 (discipline) | backend discipline .NET Guidelines §9.2 Organize Endpoints by Feature |
| Keep the `Auth` OpenAPI tag? | Yes, with `WithTags("Auth")` on the convention builder `MapDmAuthEndpoints` returns; without it the operations are tagged `DmAuthLoginEndpoint` and `DmAuthLogoutEndpoint` | 1 (measured) | base `AuthEndpoints.cs:31`; architect's scratch OpenAPI document |
| What does a trailing-slash origin do at startup? | `AddDmAuth` throws `InvalidOperationException` with `The DM Auth setting AllowedReturnOrigins has an invalid entry at index <n>` | 1 | package `Internal/DmAuthOptionsValidator.cs:112-113`, called from `DmAuthServiceCollectionExtensions.cs:67` |
| Does any configured origin end in `/`? | No | 1 | `appsettings.Development.json:20-22`; `appsettings.json:25`; `infra/scripts/bootstrap-dmfitness.ps1:337` |
| Does the CORS policy need an edit? | No: it allows `CsrfHeaderMiddleware.HeaderName`, which becomes `X-Requested-With` | 1 | `Program.cs:79-81` |
| Does the preflight test depend on whether CORS echoes the requested headers? | No: C21 requests both `content-type` and `x-requested-with` through the shared `CredentialedPreflight` helper (base `CorsTests.cs:150`) and asserts both | 4 (judgment) | `CorsTests.cs:57-86,134-153` |
| Does a status-only assertion catch a case-insensitive comparison? | No: the package's own 400 answers instead, so C18-C20 also assert `application/problem+json` | 1 (measured) | architect's scratch injection at base `CsrfHeaderMiddleware.cs:46` |
| Does any test check the e2e fixture's `Access-Control-Allow-Headers`? | No: with the old value the e2e still passes, so F8 is unchecked by tests and the report says so | 1 (measured) | architect's scratch e2e run |
| Does the client comment beside the header change? | Yes: it states `X-CSRF: 1` and cites `contracts/auth-api.openapi.yaml`, a session contract describing the retired header, so F5 rewrites it and drops the path | 1 | base `client.ts:26`; backlog row 16 |
| Which docs describe behaviour that changes? | `docs/deployment.md` §11.4 ("The error names the setting.", base `:646`), false for a trailing-slash origin, and §12.6's `Cors__AllowedOrigins__0` row (base `:839`). README.md never mentions `Cors:AllowedOrigins`, and its sign-in steps and §14 still hold | 1 | `grep -n AllowedOrigins README.md docs/deployment.md`; README.md:199-207; deployment.md:978-991 |
| Which hash do F10 and D5 read? | The working-tree file, which is CRLF under `core.autocrlf`; the committed blobs hash differently | 1 (measured) | `sha256sum` against `git show HEAD:<path> \| sha256sum` in the worktree |
| Can the three tasks run at once? | Yes: only T1 runs dotnet, only T2 runs npm (its outputs are ignored), T3 builds nothing, and each injects only into files it owns | 1 | `src/DMFitness.Client/.gitignore`; Web csproj, sln and `Directory.Build.props` hold no client build |
| Which package shortcomings are there beyond the five from Gate 1? | Internal OpenAPI tags and no response types, a private header value, an internal origin check, a validator error naming the option instead of the key, no `CancellationToken`, and a local return URL honoured on the API's origin; merged with the five into item 21's eight rows | 1 | package `DmAuthEndpointRouteBuilderExtensions.cs:49-59`; `Endpoints/DmAuthLogoutEndpoint.cs:16,18,41`; `Endpoints/DmAuthLoginEndpoint.cs:40-43`; `Internal/DmAuthAllowedReturnOrigins.cs:11,43`; `Internal/DmAuthOptionsValidator.cs:113`; `Endpoints/DmAuthReturnUrl.cs:37-39` |

## Contracts

- [`contracts/auth-http.md`](contracts/auth-http.md): O1 the anti-forgery header, O2 the CORS allowed request headers, O3 the sign-in and sign-out endpoints.

## Open questions

None. E2 was answered at Gate 2 and its condition held before the freeze.

### Gate 2 decisions

- D1 (E2): freeze only once 0.4.0 restores from nuget.org; it restored at 22:15Z, before the freeze.
- D2: T2 runs `npm ci` in the worktree's `src/DMFitness.Client`, so F1-F4, F6, F7 and F11-F14 are measured.
- D3: the orchestrator fills items 21-25 at Gate 3 from the evidence named in `coverage.md`.
