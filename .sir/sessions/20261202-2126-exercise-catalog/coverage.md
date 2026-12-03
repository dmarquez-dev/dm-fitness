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
| DoD1 `Exercise` entity, no owner | T1 | covered | met: T1 20/20 met (C18 amended by A1) |
| DoD2 mapping, first migration, no pending model changes | T2 | covered | met: T2 18/18 met |
| DoD3 vendored seed and notice | T2 | covered | met: T2 18/18 met |
| DoD4 `UseSeeding`/`UseAsyncSeeding`, 876 then none | T2 (implementation, CLI check), T4 (tests) | covered | met: T2 18/18 met; T4 27/27 met |
| DoD5 list endpoint | T1, T2, T3 (401, 400), T4 (behaviour on SQL Server) | covered | met: T1 20/20, T2 18/18, T3 17/17, T4 27/27 met |
| DoD6 detail endpoint | T1, T2, T3 (401, malformed id), T4 | covered | met: T1 20/20, T2 18/18, T3 17/17, T4 27/27 met |
| DoD7 tests on real SQL Server, locally and in CI, fail not skip | T4 (tests, fixture, workflow); orchestrator (the CI run itself) | covered locally by T4; the CI run is the orchestrator's, read at closeout from `closeout.mjs wait`'s `checks` outcome and recorded in `report.md` and the review exit summary (decision D3: confirmed) | met locally: T4 27/27 met (red step C3 with DMFITNESS_TEST_SQLSERVER unreachable); the CI run is applied after approval, read from `closeout.mjs wait` `checks` at closeout |
| DoD8 routes, header link, list opens detail | T6, T7 | covered | met: T6 26/26, T7 19/19 met |
| DoD9 320 px reflow, accessible names, keyboard | T6, T7 | covered | met: T6 26/26, T7 19/19 met |
| DoD10 Vitest and Playwright | T5, T6, T7 | covered | met: T5 17/17, T6 26/26, T7 19/19 met |
| DoD11 roadmap statuses | T8 | covered | met: T8 10/10 met |
| DoD12 README and CLAUDE.md | T8 | covered | met: T8 10/10 met |
| DoD13 all six commands pass at the session tip | T1–T7 at each task's commit; orchestrator at the tip | each task proves its own commands; the run at the tip is the orchestrator's: all six run in the worktree at Gate 3, outputs recorded in `report.md` (decision D3: confirmed) | met: run by the orchestrator in the worktree at `d967d5f`: build 0 Warning(s) 0 Error(s); test Unit 72 passed, Integration 78 passed, 0 failed; npm build, lint exit 0; npm test 73 passed (12 files); test:e2e 29 passed |

<!-- Contract operations: one row per declared contract operation. `Operation`,
     `Consuming task`, and `Gate 2` are written at Gate 2; `Implementing task`
     and `End state` are written at Gate 3. -->

| Operation | Implementing task | Consuming task | Gate 2 | End state |
|---|---|---|---|---|
| `Exercise` constructor | T1 | T2 (seeder) | covered; predicted `called` | called: `src/DMFitness.Infrastructure/Persistence/Seed/ExerciseSeeder.cs:132`; prediction confirmed |
| `ListExercisesQuery` | T1 | T3 | covered; predicted `called` | called: `src/DMFitness.Web/Features/Exercises/ExerciseEndpoints.cs:137`; prediction confirmed |
| `GetExerciseQuery` | T1 | T3 | covered; predicted `called` | called: `src/DMFitness.Web/Features/Exercises/ExerciseEndpoints.cs:177`; prediction confirmed |
| `IExerciseReadRepository.ListAsync` | T1 | T1 (`ListExercisesQueryHandler`; T2 implements the port) | covered; predicted `called` | called: `ListExercisesQueryHandler.cs:40` (second search; absent at base); prediction confirmed |
| `IExerciseReadRepository.GetByIdAsync` | T1 | T1 (`GetExerciseQueryHandler`; T2 implements the port) | covered; predicted `called` | called: `GetExerciseQueryHandler.cs:30` (second search; absent at base); prediction confirmed |
| `GET /api/exercises` (`listExercises`) | T3 | T5 (`exerciseApi.list`); T4 tests, T7 stubs | covered | called: `src/DMFitness.Client/src/api/exerciseApi.ts:22` |
| `GET /api/exercises/{id}` (`getExercise`) | T3 | T5 (`exerciseApi.get`); T4 tests, T7 stubs | covered | called: `src/DMFitness.Client/src/api/exerciseApi.ts:27` |
| Seed resource `DMFitness.Infrastructure.Persistence.Seed.exercises.json` | T2 | T4 | covered | applied: embedded in `DMFitness.Infrastructure.csproj:20`, read by `ExerciseSeeder.ResourceName` |
| `InternalsVisibleTo` test seam | T2 | T4 | covered | applied: `DMFitness.Infrastructure.csproj:24` |
| `dotnet ef` design-time commands | T2 | T8 (README), T2 (its own CLI checks) | covered | applied: `FitnessDbContextDesignTimeFactory.cs:11`; README command checked by T8 C4-C5 |
| `DMFITNESS_TEST_SQLSERVER` and CI SQL Server | T4 | T8 (README, CLAUDE.md) | covered | applied: `SqlServerTestServer.cs:14`, `.github/workflows/ci.yml:38` |
| `exerciseApi.list` | T5 | T6 | covered; predicted `called` | called: `src/DMFitness.Client/src/api/exerciseQueries.ts:15` (second search; absent at base); prediction confirmed |
| `exerciseApi.get` | T5 | T6 | covered; predicted `called` | called: `src/DMFitness.Client/src/api/exerciseQueries.ts:23` (second search; absent at base); prediction confirmed |
| `exerciseListQueryOptions` | T5 | T6 | covered; predicted `called` | called: `src/DMFitness.Client/src/pages/ExercisesPage.tsx:76`; prediction confirmed |
| `exerciseQueryOptions` | T5 | T6 | covered; predicted `called` | called: `src/DMFitness.Client/src/pages/ExerciseDetailPage.tsx:14`; prediction confirmed |
| Types and vocabularies in `types/exercise.ts` | T5 | T6, T7 | covered | applied: imported by `ExercisesPage.tsx`, `ExerciseList.tsx`, `ExerciseDetails.tsx`, `exerciseApi.ts`, `exerciseQueries.ts` |
| Routes `/exercises`, `/exercises/$exerciseId`, header link, UI names | T6 | T7, T8 (README manual check) | covered | applied: `router.tsx:69`, `router.tsx:76`, `AppHeader.tsx:37` |
