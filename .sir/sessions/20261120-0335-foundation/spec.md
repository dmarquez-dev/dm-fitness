# Foundation

Give dm-fitness a building, tested skeleton: a .NET 10 clean-architecture API with CQRS and DDD
building blocks, and a React client, each with one end-to-end health path and tests, runnable
locally with one command per side.

## Context

At `100e1c0` the repository holds a Visual Studio `.gitignore`, `CLAUDE.md` (the branching and
PR convention) and `.sir/config.json`. Nothing builds yet. The layout and stack mirror the
sibling `../dm-auth` repository, and the code conventions are the user's `../dm-conventions`,
composed into this session's `disciplines/`. Dev environment: local SQL Server at
`localhost\Dev`, plus Azure Key Vault and Application Insights.

## Definition of done

- [ ] DOD1. `global.json` pins SDK `10.0.400` with `rollForward: latestPatch`; root `Directory.Build.props` sets `TargetFramework` `net10.0`, `Nullable` `enable`, `ImplicitUsings` `enable`.
- [ ] DOD2. `src/DMFitness.sln` holds `src/DMFitness.{Domain,Application,Infrastructure,Web}` and `tests/DMFitness.Tests.{Unit,Integration}`, and `dotnet build src/DMFitness.sln` exits 0.
- [ ] DOD3. Project references follow the dependency rule: Domain references no project; Application references only Domain; Infrastructure references Application; Web references Application and Infrastructure; no src project references a test project.
- [ ] DOD4. Domain holds the DDD building blocks the backend conventions describe (entity base, value-object base, domain exception), each with unit tests.
- [ ] DOD5. Application holds the CQRS plumbing: command and query abstractions (commands return the conventions' `Result<T>`, queries return their DTO directly), a hand-rolled dispatcher with no mediator package, handler registration through one Application DI extension, and a validation pipeline behavior that runs validators before a handler. Unit tests cover the behavior's pass and fail paths.
- [ ] DOD6. `GET /health` returns 200 with a JSON body carrying `status` `"Healthy"`, produced by a query dispatched through the CQRS pipeline (Web → dispatcher → handler), not computed in the endpoint.
- [ ] DOD7. An unhandled exception returns a ProblemDetails response (`application/problem+json`, status 500) with no stack trace outside Development.
- [ ] DOD8. In Development the API serves an OpenAPI document at `/openapi/v1.json`.
- [ ] DOD9. CORS allows the dev client origin `http://localhost:5173`; a preflight from another origin gets no `Access-Control-Allow-Origin`.
- [ ] DOD10. Infrastructure registers an EF Core SQL Server `DbContext`; `appsettings.Development.json` points its connection string at `localhost\Dev`; `GET /health/ready` includes a database check and `GET /health` does not.
- [ ] DOD11. The Azure Key Vault configuration source is added only when `KeyVault:Uri` is set, and is required outside Development (`KeyVault:Required`, true in `appsettings.json`, false in `appsettings.Development.json`). Telemetry goes through the Microsoft OpenTelemetry Distro, registered only when an Application Insights connection string is configured. With neither configured, the app starts in Development and every automated test passes. (Amended by E2 B2 and B6.)
- [ ] DOD12. `dotnet test src/DMFitness.sln` exits 0. It runs the unit tests and an integration test that calls `GET /health` through `WebApplicationFactory`, needing no SQL Server, network or Azure credentials.
- [ ] DOD13. `src/DMFitness.Client` is React + Vite + TypeScript; `npm run build` (typecheck included) and `npm run lint` exit 0.
- [ ] DOD14. The client has a typed API client for `GET /health`, called through TanStack Query, and a route rendering the result: the status text on success, an error message on failure.
- [ ] DOD15. `npm test` (Vitest) exits 0, covering the health page's success and failure states.
- [ ] DOD16. `npm run test:e2e` (Playwright) exits 0, with a spec that loads the health page and sees the status the API returned. The API is stubbed at the network layer, so no backend has to run.
- [ ] DOD17. README and `CLAUDE.md` name the build, test and run commands for both sides. The `## Branching and pull requests` section of `CLAUDE.md` is byte-identical to `100e1c0`.
- [ ] DOD18. No identity system is added: no ASP.NET Core Identity, JWT bearer or other authentication package, and no user or credential tables.
- [ ] DOD19. Human check. Run `dotnet run --project src/DMFitness.Web` and `npm run dev` in `src/DMFitness.Client`, then open `http://localhost:5173`. The health page shows `Healthy`, fetched from the running API (visible as a `/health` request in the browser's network tab). Stopping the API and reloading shows the error state instead. Readiness: create the empty database once with `sqlcmd -S localhost\Dev -E -C -Q "CREATE DATABASE DMFitness"`, run the API, and open `http://localhost:5080/health/ready`. It shows `status` `Healthy` with a `database` entry `Healthy`. With SQL Server stopped it shows `Unhealthy` and HTTP 503. The health page rendering `Healthy` from `:5080` while served from `:5173` is the CORS observation.

## Scope

The API skeleton, the CQRS and DDD plumbing, the health path through every layer, dev-environment
wiring (SQL Server, Key Vault, Application Insights), and the client skeleton with its health page
and tests.

### Not in scope

- Domain features (workouts and so on).
- CI pipelines and deployment configuration.
- Authentication and authorization. SSO from DM Auth comes later and is carried to
  `.sir/backlog.md` at Gate 3.
- EF Core migrations and entities. The `DbContext` exists with no tables.
- Provisioning Azure resources.

## Assumptions

| Question | Answer | Rung | Evidence |
|---|---|---|---|
| Where does the `.sln` live? | `src/DMFitness.sln`; commands run from the repo root with the explicit path | 1 | `../dm-conventions/backend/backend-conventions.md:27` |
| Which Key Vault and telemetry packages? | `Azure.Extensions.AspNetCore.Configuration.Secrets` and the Microsoft OpenTelemetry Distro, `Microsoft.OpenTelemetry` (E2 B2; replaces `Microsoft.ApplicationInsights.AspNetCore`) | 1 | `disciplines/backend.md` (dotnet-guidelines §10.3); NuGet `Microsoft.OpenTelemetry` listed, measured 2026-11-20 |
| How do the build and tests avoid Azure? | Key Vault is bootstrapped before service registration and added only when `KeyVault:Uri` is set; `KeyVault:Required` is true in `appsettings.json` and false in Development, so a missing URI fails startup only outside Development (E2 B6, ADR-008 as amended). `ManagedIdentityCredential` outside Development, `DefaultAzureCredential` in it. Integration tests set `KeyVault:Required` false. Telemetry is registered only with a connection string | 1 | discussion.md, Decisions (dev environment); `../dm-conventions/architecture/architecture-decisions.md` ADR-008 at `55a193e` |
| Do queries return `Result<T>`? | No. Commands return `Result<T>`; queries return their DTO directly | 1 | `disciplines/backend.md:173` (backend-conventions §2, Queries) |
| Which layer does Infrastructure reference? | Application (it implements Application's `IHealthCheckRunner`), as in dm-auth | 1 | DOD3; `../dm-auth/src/DMAuth.Infrastructure` |
| Which test libraries? | xUnit v3, AwesomeAssertions and NSubstitute (E2 B3: FluentAssertions 8 is commercially licensed, which fails the licence rule) | 1 | `disciplines/backend.md` (dotnet-format §12); NuGet `AwesomeAssertions` listed, measured 2026-11-20 |
| Which Playwright version? | Exactly `1.59.1`, whose chromium build is already in the local Playwright cache, so nothing downloads outside the worktree | 1 | dm-auth `playwright-core/browsers.json` (architect's measurement) |
| Code-based or file-based routes? | Code-based: one route, no Vite plugin and no generated `routeTree.gen.ts` | 4 | One route this session |
| May injected defects run beside a parallel task? | Yes. The .NET chain (T1→T2→T3) and the client chain (T4→T5) share no build output or source, and each chain is serial. T6 runs last | 1 | manifest `dependsOn`; architect's build-concurrency answer |
| Is the `test:e2e` script name kept? | Yes, as DOD16 names it (the Playwright guideline's example says `e2e`) | 4 | DOD16 |
| How does the DB health check avoid breaking tests? | The DB check is tagged for `/health/ready` only; the integration test hits `/health` | 4 | DOD12 requires no SQL Server |
| How does Playwright run without the API? | It stubs `/health` with `page.route` | 4 | DOD16 |
| Where do the discipline fragments come from? | `.sir/config.json` `disciplines` names `../dm-conventions` files. The knob is written on the feature branch and committed with the session records | 1 | discussion.md, Context; `sir-disciplines` |
| Which frontend libraries beyond the TanStack ones? | Tailwind, plus react-hook-form and zod when forms arrive (none in this session). ESLint for lint | 1 | `../dm-conventions/frontend/frontend-conventions.md:54-56`; `../dm-conventions/frontend/react-format.md:89` |

## Contracts

- [`contracts/application-health.cs`](contracts/application-health.cs): the Application health surface (`IQuery<T>`, the health DTOs, `GetHealthQuery`, `IHealthCheckRunner`, `AddApplication`, the dispatch entry point).
- [`contracts/infrastructure-registration.cs`](contracts/infrastructure-registration.cs): `AddInfrastructure`, `ConnectionStrings:FitnessDb`, and the `database` readiness check.
- [`contracts/health-api.openapi.yaml`](contracts/health-api.openapi.yaml): `GET /health`, `GET /health/ready`, CORS, and the 500 ProblemDetails.
- [`contracts/health-page.md`](contracts/health-page.md): the `/` route, the `HealthResponse` type, and the page's accessible states.

## Open questions

None. Gate 2 settled the three it held:

- D1. The CQRS dispatcher is hand-rolled, with no mediator package. The user wants no dependency whose licence could change later. This departs from ADR-001's MediatR.
- D2. The router is TanStack Router, with code-based routes.
- D3. `GET /health/ready` and the CORS response are checked by extending the DOD19 human check.
