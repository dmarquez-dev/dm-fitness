# Exercise catalog

A signed-in user browses and searches a seeded exercise catalog on a phone, served from SQL Server
through a new authenticated read API.

## Context

- Roadmap milestone 3 feature 1, `.sir/backlog.md:7`. Milestones 1 and 2 are delivered (sessions
  `20261120-0335-foundation`, `20261124-0131-ci-pull-requests`, `20261202-0008-dm-auth-sso`), but
  `docs/roadmap.md:32` still reads milestone 2 **Status: Not started**.
- `src/DMFitness.Infrastructure/Persistence/FitnessDbContext.cs` maps no entities and the
  repository has no EF Core migration, so this session adds the first one.
- The API has CQRS plumbing (`IDispatcher`, `IQuery`, `ValidationBehavior`), a default-deny
  authorization fallback, and minimal-API endpoint groups per feature (`src/DMFitness.Web/Features/*`).
  The client is React 19 with TanStack Router (code-based routes) and Query, guarding signed-in
  routes with `RequireAuth`.
- The integration suite hosts the API against an unreachable SQL Server
  (`DMFitnessApiFactory.UnreachableConnectionString`), so no existing test touches a database.
  CI (`.github/workflows/ci.yml`) runs on `ubuntu-latest` with no database. Locally,
  `localhost\Dev` is SQL Server 17.0 (2025), collation `SQL_Latin1_General_CP1_CI_AS`; Docker is
  not installed.
- Every later MVP feature (custom exercises, workout logging, programs) builds on the catalog.

## Definition of done

- [ ] DoD1. `DMFitness.Domain` has an `Exercise` entity carrying name, force, level, mechanic,
  equipment, primary muscles, secondary muscles, instructions and category, plus the source's
  stable `id` slug; it has no owner column.
- [ ] DoD2. `FitnessDbContext` maps `Exercise`, and the repository's first EF Core migration
  creates its table; `dotnet ef migrations has-pending-model-changes` reports no pending changes.
- [ ] DoD3. A vendored seed file in `DMFitness.Infrastructure` holds the 876 records of
  free-exercise-db `dist/exercises.json` at commit `f00c92c7dcf1216a928a52c3706c7ce8e2f71ed5`
  with the `images` field removed from every record, and a notice beside it records the source
  URL, that commit, the Unlicense and the sha256 of the upstream file
  (`5bb747e3fc658f095a60dcbf6d53c96627acdcc6ffb6fffde86f7e26995d40bf`).
- [ ] DoD4. Seeding runs through EF Core's `UseSeeding`/`UseAsyncSeeding`: on an empty table it
  inserts all 876 exercises, and run a second time it inserts none.
- [ ] DoD5. `GET /api/exercises` answers a signed-in user with a page of exercises ordered by name,
  narrowed by a case-insensitive, literal name-contains search and optional muscle, equipment,
  level and category filters, with the total count; out-of-range paging or an over-long search is
  a 400 ProblemDetails; an anonymous request is a 401.
- [ ] DoD6. `GET /api/exercises/{id}` answers a signed-in user with one exercise's full detail, an
  unknown or malformed id with 404 ProblemDetails, and an anonymous request with 401.
- [ ] DoD7. Automated tests run DoD4, DoD5 and DoD6 against a real SQL Server, locally and in CI;
  with no reachable server they fail rather than skip.
- [ ] DoD8. The client has a catalog route and an exercise detail route, both behind `RequireAuth`;
  the header links signed-in users to the catalog, which lists exercises with a search box and the
  four filters, and each listed exercise opens its detail.
- [ ] DoD9. At a 320 CSS px wide viewport (WCAG 2.2 SC 1.4.10 Reflow) the catalog and detail
  screens show no horizontal scrollbar, every control has an accessible name, and the search,
  filters and list are usable by keyboard alone, with a visible focus indicator.
- [ ] DoD10. Vitest covers the catalog API module and both screens, and Playwright covers browsing,
  searching, filtering and opening a detail against the stubbed API at a phone viewport.
- [ ] DoD11. `docs/roadmap.md` reads milestone 2 **Status: Done** naming its sessions and noting
  that its feature 3 stays open in the backlog, and milestone 3 **Status: In progress**.
- [ ] DoD12. `README.md` explains applying the migration and seeding the local database, and states
  what the test suites now need from SQL Server; `CLAUDE.md` no longer says SQL Server is needed
  only for `/health/ready`.
- [ ] DoD13. `dotnet build`, `dotnet test`, `npm run build`, `npm run lint`, `npm test` and
  `npm run test:e2e` all pass at the session tip.

## Scope

The entity, its migration and seed, the read API, the browse/search and detail screens, their
tests, CI's SQL Server, and the roadmap, README and CLAUDE.md updates above.

The Gate 3 human check: with the local `DMFitness` database migrated and seeded by the README's
command (no task touches that database), signed in at a phone-width viewport, the header's
`Exercises` link lists seeded exercises, search and filters narrow the list, and an exercise opens
to its detail.

### Not in scope

- User-owned custom exercises (`.sir/backlog.md:8`); the table leaves room for an owner column.
- Exercise images from free-exercise-db.
- Any write endpoint for exercises, and migrating or seeding at API startup.
- `.sir/backlog.md:6` (the `DomainException` 400 integration test) stays open: no endpoint here
  raises a `DomainException`.

## Assumptions

| Question | Answer | Rung | Evidence |
|---|---|---|---|
| Is free-exercise-db still Unlicense, and which commit is pinned? | Unlicense; `f00c92c7dcf1216a928a52c3706c7ce8e2f71ed5` (2026-09-27), the tip of `main` on 2026-12-02 | 3 | `gh api repos/yuhonas/free-exercise-db/license` → `Unlicense LICENSE.md`; `gh api repos/yuhonas/free-exercise-db/commits/main` |
| Does every record carry the nine discussed fields? | Yes: all 876 carry them, plus `id` and `images`; `force`, `mechanic` and `equipment` can be null | 3 | `dist/exercises.json` at the pinned commit: each key on 876 records; null force 30, mechanic 87, equipment 77 |
| Is the source `id` kept? | Yes, as `SourceId` with a unique index, so seeding can tell which rows exist | 4 | 876 unique ids in the pinned file; `contracts/persistence-exercises.md` |
| What id do the API and client URLs use? | The internal GUID `Id`, not the source slug, so custom exercises later share one id scheme | 4 | judgment; `contracts/exercises-api.openapi.yaml` |
| How are the list fields stored? | EF Core primitive collections, as JSON arrays in `nvarchar(max)` columns | 4 | `contracts/persistence-exercises.md` table; muscle filter via `Contains` on the collection |
| How does seeding stay idempotent? | It inserts each seed record whose `id` is not already a `SourceId`, and never updates or deletes | 4 | `contracts/persistence-exercises.md` "Seeding" |
| Where is seeding configured? | `FitnessDbContext.OnConfiguring`, with both `UseSeeding` and `UseAsyncSeeding`, because EF tools call only the synchronous one | 3 | https://learn.microsoft.com/ef/core/modeling/data-seeding |
| How do the EF tools build the context? | A design-time factory in Infrastructure, which is both target and startup project, so `Program.cs` and the DM Auth settings are never needed | 3 | EF Core tools reference (design-time creation); `contracts/persistence-exercises.md` |
| Which new package is added? | `Microsoft.EntityFrameworkCore.Design` 10.0.15 (MIT), `PrivateAssets="all"`, in Infrastructure; nothing else, client included | 3 | nuget.org nuspec for 10.0.15 |
| What limits apply to the list? | page 1–10000, pageSize 1–100 (default 20), search at most 100 characters after trimming | 4 | judgment; `contracts/exercises-api.openapi.yaml` |
| Is an unknown filter value an error? | No: 200 with no items and `totalCount` 0 | 4 | judgment; `contracts/exercises-api.openapi.yaml` |
| What shape is a 400? | ASP.NET's `ValidationProblem` (`errors: {param: [msg]}`), which the client's existing ProblemDetails type already reads; dotnet-guidelines §9.4's list form governs a failed `Result<T>`, which these queries do not return | 1 | `src/DMFitness.Client/src/api/client.ts`; composed `disciplines/backend.md` §9.4 |
| Where do the filter vocabularies live on the client? | Hard-coded in `types/exercise.ts`, exactly the seed's values (17 muscles, 12 equipment, 3 levels, 7 categories) | 1 | the pinned seed file's value sets |
| Where is the catalog's list state? | In the URL's search params, so deep links and back navigation restore it | 4 | `contracts/client-exercises.md` "Routes" |
| What phone width is checked? | 320 CSS px, WCAG 2.2 Reflow's width | 1 | `src/DMFitness.Client/tests/e2e/auth.spec.ts:153-154` |
| Can tasks build concurrently? | Not within the .NET chain (shared `obj/`/`bin/`, one SQL Server): T1→T2→T3→T4→T8. The client chain T5→T6→T7 runs beside it; the solution holds no client project | 1 | `src/DMFitness.sln`; each project's `obj/` lives in the worktree |
| What does `localhost\Dev` look like to the shell? | Criteria quote it as `'localhost\Dev'`: unquoted, Git Bash drops the backslash and `sqlcmd` cannot find the server | 1 | run at spec: unquoted printed `Could not open a connection to SQL Server [53]`; quoted printed the counts |

## Contracts

- [`contracts/application-exercises.cs`](contracts/application-exercises.cs): the `Exercise` entity, DTOs, queries and `IExerciseReadRepository`.
- [`contracts/persistence-exercises.md`](contracts/persistence-exercises.md): table, migration, seed resource, seeding, test seam and `dotnet ef` commands.
- [`contracts/exercises-api.openapi.yaml`](contracts/exercises-api.openapi.yaml): the HTTP surface.
- [`contracts/sqlserver-tests.md`](contracts/sqlserver-tests.md): the SQL Server test server, isolation, fail-not-skip and CI.
- [`contracts/client-exercises.md`](contracts/client-exercises.md): client types, `exerciseApi`, query options, routes and screens.

## Open questions

None.
