# Coverage

<!-- Definition of done: one row per spec.md item. `Item`, `Covering task`, and
     `Gate 2` are written at Gate 2; `End state` is written at Gate 3. -->

| Item | Covering task | Gate 2 | End state |
|---|---|---|---|
| 1. No retired member, validator or vocabulary list; `Muscles` kept read-only | T1 | covered | met: T1 10/10 |
| 2. `RemoveExerciseAttributes` drops exactly the five columns; released migrations byte-identical; no pending model changes | T2 | covered | met: T2 10/10 |
| 3. Migration test shows the five columns gone | T3 | covered | met: T3 22/22 |
| 4. Down re-adds the five columns as C-3 states; values not restored, and said so | T2, T3 | covered | met: T2 10/10, T3 22/22 |
| 5. Seed stores 876 exercises on SourceId plus the four fields; `exercises.json` byte-identical | T3 | covered | met: T3 22/22 |
| 6. POST with a name and muscles only answers 201 | T3, T1 | covered | met: T3 22/22, T1 10/10 |
| 7. PUT with a name only answers 200 | T3, T1 | covered | met: T3 22/22, T1 10/10 |
| 8. Retired body members accepted and ignored | T3 | covered | met: T3 22/22 |
| 9. List and detail JSON member sets | T3 | covered | met: T3 22/22 |
| 10. `search`, `muscle`, `source` kept; retired list parameters ignored and dropped by the client | T3, T4, T5 | covered | met: T3 22/22, T4 13/13, T5 12/12 (T5 criterion 12 amended by A1) |
| 11. OpenAPI lists five list parameters and no retired property | T3 | covered | met: T3 22/22 |
| 12. 400 keys limited to the four attributes | T3, T1 | covered | met: T3 22/22, T1 10/10 |
| 13. Client list controls and list item text | T4, T5 | covered | met: T4 13/13, T5 12/12 (T5 criterion 12 amended by A1) |
| 14. Detail page shows the three sections only | T4, T5 | covered | met: T4 13/13, T5 12/12 (T5 criterion 12 amended by A1) |
| 15. Forms show the four fields; name-only create succeeds; bodies carry four keys | T4, T5 | covered | met: T4 13/13, T5 12/12 (T5 criterion 12 amended by A1) |
| 16. sln build and test; npm build, lint, test and test:e2e | T1, T2, T3, T4, T5 | covered | met: T1 10/10, T2 10/10, T3 22/22, T4 13/13, T5 12/12 (T5 criterion 12 amended by A1) |
| 17. README updated; `docs/roadmap.md` unchanged | T6 | covered | met: T6 5/5 |
| 18. Human check (a): list controls and items | human check at Gate 3 | uncovered: D4, human check at Gate 3; the orchestrator migrates the local `DMFitness` database, checks DMAuth's `Clients` row and starts both APIs and both clients, then the user signs in once | met: human check H1 passed at Gate 3, against the stack run from the session worktree |
| 19. Human check (b): Barbell Curl's detail page | human check at Gate 3 | uncovered: D4, human check at Gate 3, same set-up as item 18 | met: human check H2 passed at Gate 3, against the stack run from the session worktree |
| 20. Human check (c): New exercise form and name-only create | human check at Gate 3 | uncovered: D4, human check at Gate 3, same set-up as item 18 | met: human check H3 passed at Gate 3, against the stack run from the session worktree |

<!-- Contract operations: one row per declared contract operation. `Operation`,
     `Consuming task`, and `Gate 2` are written at Gate 2; `Implementing task`
     and `End state` are written at Gate 3. -->

| Operation | Implementing task | Consuming task | Gate 2 | End state |
|---|---|---|---|---|
| C-1 `listExercises` | T1 | T4 (`exerciseApi.ts`, list page); tested by T3, T5 | covered | called (pre-existing): `src/DMFitness.Client/src/api/exerciseApi.ts:24`, reached from `src/DMFitness.Client/src/api/exerciseQueries.ts:19` |
| C-1 `createExercise` | T1 | T4 (create page through `ExerciseForm`); tested by T3, T5 | covered | called (pre-existing): `src/DMFitness.Client/src/api/exerciseApi.ts:36`, reached from `src/DMFitness.Client/src/pages/ExerciseCreatePage.tsx:15` |
| C-1 `getExercise` | T1 | T4 (detail and edit pages); tested by T3, T5 | covered | called (pre-existing): `src/DMFitness.Client/src/api/exerciseApi.ts:29`, reached from `src/DMFitness.Client/src/api/exerciseQueries.ts:27` |
| C-1 `updateExercise` | T1 | T4 (edit page); tested by T3 | covered | called (pre-existing): `src/DMFitness.Client/src/api/exerciseApi.ts:39`, reached from `src/DMFitness.Client/src/pages/ExerciseEditPage.tsx:22` |
| C-1 `deleteExercise` | T1 | T4 (`ExerciseDeleteDialog`, unchanged); tested by T3, T5 suites | covered | called (pre-existing): `src/DMFitness.Client/src/api/exerciseApi.ts:41`, reached from `src/DMFitness.Client/src/pages/ExerciseDetailPage.tsx:21` |
| C-2 `Exercise.CreateCustom` | T1 | T3 (`ExerciseMappingTests`) | covered | called (pre-existing): `src/DMFitness.Application/Features/Exercises/Commands/CreateExercise/CreateExerciseCommandHandler.cs:47` |
| C-2 `Exercise.Update` | T1 | T3 (`ExerciseMappingTests`) | covered | called (pre-existing): `src/DMFitness.Application/Features/Exercises/Commands/UpdateExercise/UpdateExerciseCommandHandler.cs:57` |
| C-2 `ExerciseVocabulary.Muscles` | T1 | T3 (`ExerciseVocabularySeedTests`) | covered | called (pre-existing): `src/DMFitness.Domain/Policies/ExercisePolicy.cs:156` |
| C-2 `ExerciseSummaryDto` / `ExerciseDto` | T1 | T3 (API JSON tests) | covered | called (pre-existing): `src/DMFitness.Infrastructure/Persistence/Repositories/ExerciseReadRepository.cs:57` and `:100` |
| C-2 EF model (`ExerciseConfiguration`) | T1 | T2 (`dotnet ef migrations add`) | covered | applied: `modelBuilder.ApplyConfigurationsFromAssembly` at `src/DMFitness.Infrastructure/Persistence/FitnessDbContext.cs:58`, present at base |
| C-2 `ExerciseSeeder.ResourceName` | T1 | T3 (`ExerciseSeedFile.cs`) | covered | called (pre-existing): `src/DMFitness.Infrastructure/Persistence/Seed/ExerciseSeeder.cs:104` |
| C-3 `RemoveExerciseAttributes` migration | T2 | T3 (migration tests); T6 (README names it) | covered | applied: found by EF Core through the `[Migration("20261223212416_RemoveExerciseAttributes")]` attribute in its Designer and run by `dotnet ef database update` (README); no src file calls it by name |
| C-4 client types | T4 | T5 (`exercises.spec.ts` imports them) | covered | called (pre-existing): `ExerciseSummary` at `src/DMFitness.Client/src/components/ExerciseList.tsx:8`; `Exercise`, `ExerciseInput`, `ExerciseListParams` in `src/DMFitness.Client/src/api/exerciseApi.ts` signatures (`:23`, `:36`) |
| C-4 API module, router search and screens | T4 | T5 (e2e); T6 (README manual check) | covered | called (pre-existing): `validateExercisesSearch` at `src/DMFitness.Client/src/router.tsx:89`; `exerciseApi` at `src/DMFitness.Client/src/api/exerciseQueries.ts:19`; screens applied through the routes in `src/DMFitness.Client/src/router.tsx` |
