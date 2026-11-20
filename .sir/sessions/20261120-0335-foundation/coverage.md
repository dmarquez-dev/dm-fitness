# Coverage

<!-- Definition of done: one row per spec.md item. `Item`, `Covering task`, and
     `Gate 2` are written at Gate 2; `End state` is written at Gate 3. -->

| Item | Covering task | Gate 2 | End state |
|---|---|---|---|
| DOD1 SDK pin and shared build properties | T1, T2, T3 | covered | met: T1 31/31, T2 12/12, T3 29/29 |
| DOD2 solution holds the six projects and builds | T3 | covered | met: T3 29/29 |
| DOD3 project references follow the dependency rule | T1, T2, T3 | covered | met: T1 31/31, T2 12/12, T3 29/29 |
| DOD4 DDD building blocks with unit tests | T1 | covered | met: T1 31/31 |
| DOD5 CQRS plumbing and validation behavior | T1 | covered | met: T1 31/31 (criterion 23 as amended by A12) |
| DOD6 `GET /health` through the CQRS pipeline | T1, T3 | covered | met: T1 31/31, T3 29/29 |
| DOD7 unhandled exception returns ProblemDetails | T3 | covered | met: T3 29/29 |
| DOD8 OpenAPI document in Development | T3 | covered | met: T3 29/29 |
| DOD9 CORS for the dev client origin | T3 | covered | met: T3 29/29 |
| DOD10 SQL Server DbContext and `/health/ready` database check | T2, T3 | covered | met: T2 12/12, T3 29/29 |
| DOD11 Key Vault conditional and required outside Development, telemetry only when configured | T3 | covered | met: T3 29/29 |
| DOD12 `dotnet test` with no SQL, network or Azure | T3 | covered | met: T3 29/29 |
| DOD13 client builds and lints | T4, T5 | covered | met: T4 24/24, T5 8/8 |
| DOD14 typed API client, TanStack Query, routed page | T4 | covered | met: T4 24/24 |
| DOD15 Vitest covers success and failure | T4, T5 | covered | met: T4 24/24, T5 8/8 |
| DOD16 Playwright e2e with a stubbed API | T5 | covered | met: T5 8/8 |
| DOD17 README and CLAUDE.md commands; branching section unchanged | T6 | covered | met: T6 10/10 |
| DOD18 no identity system | T6 (T2 checks no tables) | covered | met: T6 10/10, T2 12/12 |
| DOD19 human check: health page shows the running API's status | human check (T3 builds the run profile, T4 the `dev` script, T6 documents the steps) | covered (human check) | met: H1 passed (user, from the worktree); H2 met by `curl -i http://localhost:5080/health/ready` against the user's running API: `200 OK`, `{"status":"Healthy","checks":[{"name":"database","status":"Healthy"}]}` (the user's own attempt opened `:5173/health/ready`, the client, which has no such route) |

<!-- Contract operations: one row per declared contract operation. `Operation`,
     `Consuming task`, and `Gate 2` are written at Gate 2; `Implementing task`
     and `End state` are written at Gate 3. -->

| Operation | Implementing task | Consuming task | Gate 2 | End state |
|---|---|---|---|---|
| `AddApplication` | T1 | T3 (`Program.cs`) | covered | called: `src/DMFitness.Web/Program.cs:45` |
| Dispatching `GetHealthQuery` (returns `HealthDto`) | T1 | T3 (`HealthEndpoints`) | covered | called: `src/DMFitness.Web/Features/Health/HealthEndpoints.cs:64,84` |
| `HealthScope`, `HealthState`, `HealthCheckDto` | T1 | T2, T3 | covered | called: `src/DMFitness.Infrastructure/HealthChecks/HealthCheckRunner.cs`, `src/DMFitness.Web/Features/Health/HealthEndpoints.cs` |
| `IHealthCheckRunner.RunAsync` | T1 (interface; T2 implements it in `HealthCheckRunner.cs`) | T1 (the `GetHealthQuery` handler); T3 substitutes it in tests | covered | called: `src/DMFitness.Application/Features/Health/Queries/GetHealth/GetHealthQueryHandler.cs:31` (whole-repository fallback; absent at base `100e1c0`) |
| `IQuery<T>` | T1 | T3 (through `GetHealthQuery`) | covered | called: `src/DMFitness.Application/Features/Health/Queries/GetHealth/GetHealthQuery.cs:14` (whole-repository fallback; absent at base `100e1c0`), dispatched from `HealthEndpoints.cs:64` |
| `AddInfrastructure` and `ConnectionStrings:FitnessDb` | T2 | T3 (`Program.cs`) | covered | called: `src/DMFitness.Web/Program.cs:46` |
| `GET /health` | T3 | T4 (`healthApi`), T5 (stub) | covered | called: `src/DMFitness.Client/src/api/healthApi.ts:6` |
| `GET /health/ready` | T3 | none | uncovered: D3 routed it to the DOD19 human check (create the empty `DMFitness` database, open `:5080/health/ready`, see `database` `Healthy`; T6 documents the step) | met: human check H2, `curl -i http://localhost:5080/health/ready` returned `200 OK` with `database` `Healthy` |
| CORS allowed-origin response and preflight | T3 | none (only the browser, in the DOD19 human check) | uncovered: D3 routed it to the DOD19 human check (the page at `:5173` renders the response from `:5080`) | met: human check H1 passed (user: page at `:5173` showed `Healthy` from `:5080`) |
| 500 ProblemDetails | T3 | T4 (treats any non-2xx as an error) | covered | applied: `src/DMFitness.Web/Common/Errors/GlobalExceptionHandler.cs`, registered at `src/DMFitness.Web/Program.cs:51,52,65` |
| `/` page roles and the `HealthResponse` type | T4 | T5 | covered | called: `src/DMFitness.Client/src/api/healthApi.ts:1,6` (whole-repository fallback; absent at base `100e1c0`) |
