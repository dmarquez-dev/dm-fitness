# Foundation

Give dm-fitness a building, tested skeleton: a .NET 10 API solution in clean-architecture
layers with CQRS, and a React frontend, each with one end-to-end health path and test
projects, runnable locally with one command per side. The dev environment is wired for local
SQL Server plus Azure resources.

## Context

At `6f0bbfe` the repository holds only a Visual Studio `.gitignore` and `.sir/config.json`
(branch prefix `agent/`), committed and pushed as the SIR bootstrap just before this session
opened. dm-fitness is a new .NET API + frontend project. Sibling repositories it should mirror:

- `../dm-auth`: layout `src/DMAuth.{Domain,Application,Infrastructure,Web,Client}`,
  `tests/DMAuth.Tests.{Unit,Integration}`, and `Directory.Build.props` pinning `net10.0`,
  `Nullable` and `ImplicitUsings`. `DMAuth.Client` is React 19 + Vite + TanStack React Query +
  react-hook-form + zod + Tailwind + Vitest + Playwright (its `package.json`).
- `../dungeon-master/global.json`: SDK `10.0.400`, `rollForward: latestPatch`. 10.0.403 is
  installed on this machine.
- `../dm-conventions`: the user's conventions. Backend docs are `backend/backend-conventions.md`
  (CQRS, entities, value objects, policies, DI, error handling), `backend/dotnet-format.md` and
  `backend/dotnet-guidelines.md`. Frontend docs are `frontend/frontend-conventions.md`,
  `frontend/react-format.md` and `frontend/react-guidelines.md`. Testing docs are
  `testing/vitest-guidelines.md` and `testing/playwright-guidelines.md`. Also
  `architecture/architecture-decisions.md` and `git/git-conventions.md`. Every frontend doc is
  React-tagged.

## Decisions

- Track: **Standard** (Gate 1, approved by the user).
- Layout mirrors dm-auth: `src/DMFitness.Domain`, `.Application`, `.Infrastructure`, `.Web`,
  `.Client`; `tests/DMFitness.Tests.Unit`, `.Tests.Integration`; root `Directory.Build.props`
  and `global.json` (10.0.400, `latestPatch`).
- Architecture: clean architecture **plus CQRS, in support of DDD** (user, Gate 1). The
  foundation sets up the CQRS plumbing (command/query abstractions, handler registration, the
  dispatch path) and the DDD building blocks the conventions describe, shaped per
  `dm-conventions/backend/backend-conventions.md`. It is proven by the health path going
  through it, not by domain features.
- Dev environment (user, Gate 1): **local SQL Server at `localhost\Dev`** and **Azure
  resources, including Key Vault and Application Insights**. The foundation wires these:
  Infrastructure gets the SQL Server data-access setup pointed at `localhost\Dev` for
  Development; configuration reads secrets from Key Vault; telemetry goes to Application
  Insights. The spec phase decides how much is wired (for example, whether a first migration
  exists and how the health check covers the database). It must also keep the build and the
  automated tests runnable without live Azure credentials.
- Frontend (E1, user): **React + Vite + TypeScript, Vitest, Playwright, and the TanStack
  family (TanStack Query, and other TanStack libraries where they fit)**. The user said
  "TanQuery", taken to mean TanStack Query. The user is **open to suggestions after a research
  round**, so the spec phase runs a bounded research round (per `sir-inference`) on the
  TanStack choices, for example TanStack Router against React Router, and states its picks as
  Gate 2 decisions rather than defaults.
- The client has a typed API client calling the health endpoint and one page rendering its
  result. Frontend unit tests use Vitest, and there is a Playwright e2e for that page.
- API foundation in `DMFitness.Web`: health endpoint, ProblemDetails error handling, OpenAPI,
  CORS for the dev frontend origin, DI wiring per the backend conventions.
- Tests: a unit test project, and an integration test project hitting the health endpoint
  through `WebApplicationFactory`.
- README and CLAUDE.md name the build, test and run commands. `CLAUDE.md` already exists at the
  repo root, holding the branching and PR convention below. The session **adds** its
  build/test/run sections and leaves that convention intact.
- **Branching and PRs (user, after Gate 1):** follow `CLAUDE.md` → *Branching and pull
  requests*. In short: pull `main` before branching, work on `agent/<id>`, and at Gate 3 commit
  the session records on the feature branch with **no `merge-session`**. Then push the feature
  branch, never `main`. The user opens and merges the PR. For this first session there is no
  previous session PR to check.
- **Out of scope:** domain features (workouts and so on), CI pipelines and deployment config.
- **Auth is deferred, with a known destination** (user, Gate 1): once the site is live, SSO
  will come from the DM Auth service via DM Auth accounts. This session builds no auth. It
  should leave the auth seam unobstructed (no competing identity system), and the SSO
  integration goes to `.sir/backlog.md` at Gate 3.
- Human check: run the API and the client locally and see the health page render the API's
  response.
- Dispatch models: implementers and architect on `opus`, `sir-git` on `haiku` (sir-sdlc
  defaults; `.sir/config.json` overrides only `git.branchPrefix`).
