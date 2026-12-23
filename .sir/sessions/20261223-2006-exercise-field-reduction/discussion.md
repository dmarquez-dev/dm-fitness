# Exercise field reduction

Reduce every exercise, catalog and custom alike, to name, instructions, primary muscles and
secondary muscles, dropping level, category, force, mechanic and equipment from the domain, the
schema, the seed import, the API and the client, and adding fields back only as later work needs
them. This is `.sir/backlog.md:39`, recorded by `20261222-2319-custom-exercises`, and the user's
own pick for this session as part of getting DM Fitness ready for v1.

## Context

- Base: `main` at `ea354be` (preflight fast-forwarded and printed this head).
- Closeout: PR mode, `gh` ready; preflight found no `CLAUDE.md` or auto-memory line overriding
  the PR closeout.
- `src/DMFitness.Domain/Entities/Exercise/Exercise.cs` holds the five properties (`Force`,
  `Level`, `Mechanic`, `Equipment`, `Category`; `Level` and `Category` non-null, the other three
  nullable) and takes them in both constructors: the public catalog constructor (`:54-64`), which
  requires `level` and `category` as text, and the private constructor EF Core binds (`:129-138`).
  `ExerciseMethods.cs` beside it carries them through the custom exercise's domain methods.
- `src/DMFitness.Domain/Policies/ExercisePolicy.cs` has `ValidateLevel`, `ValidateCategory`,
  `ValidateForce`, `ValidateMechanic` and `ValidateEquipment`; `ExerciseVocabulary.cs` has the
  `Levels`, `Categories`, `Forces`, `Mechanics` and `Equipment` lists beside `Muscles`.
- `src/DMFitness.Infrastructure/Persistence/Configurations/ExerciseConfiguration.cs` maps the five
  columns (`:60-85`, max length 50 through `AttributeMaxLength`) and defines three indexes,
  `IX_Exercises_SourceId`, `IX_Exercises_OwnerSubject_Name` and `IX_Exercises_Name` (`:103-129`),
  none of which uses the five columns.
- Migrations today: `20261203003725_AddExerciseCatalog`, `20261218233429_AddDataProtectionKeys`,
  `20261223002728_AddCustomExercises`, and `FitnessDbContextModelSnapshot.cs` (Glob of
  `src/DMFitness.Infrastructure/Persistence/Migrations/*.cs`, seven files). Existing migrations
  are history and are not edited.
- Seed: `Persistence/Seed/ExerciseSeedRecord.cs` and `ExerciseSeeder.cs` read the five fields from
  `Persistence/Seed/exercises.json`, the free-exercise-db data set.
- Application: `Features/Exercises` commands (create, update, `ExerciseMapping`), validators,
  `ExerciseDto`, `ExerciseSummaryDto`, `ExerciseListCriteria` (filters `Search`, `Muscle`,
  `Equipment`, `Level`, `Category`, `Source`), and `ListExercisesQuery` and its handler.
  `Infrastructure/Persistence/Repositories/ExerciseReadRepository.cs` applies the filters.
- Web: `src/DMFitness.Web/Features/Exercises/ExerciseEndpoints.cs` and
  `Requests/ExerciseRequest.cs`.
- Client: `src/components/ExerciseDetails.tsx`, `ExerciseForm.tsx`, `src/pages/ExercisesPage.tsx`
  (filter list at `:29` onwards; `validateExercisesSearch` copies only known keys) and their
  tests, plus `tests/e2e/exercises.spec.ts` and `tests/e2e/custom-exercises.spec.ts`.
- Census (Grep tool, pattern `\b(Level|Category|Force|Mechanic|Equipment)\b`, case-sensitive):
  36 files under `src`, 19 under `tests`. That predicate also matches the five existing migration
  and snapshot files, which stay, and log `Level`/`Category` in
  `tests/DMFitness.Tests.Integration/Auth/CallbackTests.cs`, `Auth/LogSecrecyTests.cs` and
  `Common/LogEntry.cs`, which are not exercise fields and do not change. The client files use
  lower-case names as well, which this census does not count; the spec counts them its own way.
- `docs/roadmap.md:84-85` describes the free-exercise-db data set's fields; it describes the data
  set, not the app, and stays.

## Decisions

- Track: Standard (Gate 1). Branch `refactor/exercise-field-reduction`.
- The five fields leave every layer: entity and both constructors, domain methods, policy
  validators, vocabulary lists (keep `Muscles`), EF configuration, a new migration dropping the
  five columns from `Exercises`, seed record and seeder, list criteria and query, DTOs, POST and
  PUT request bodies and their validators, endpoint binding, client types, filters, detail page
  and form, and every test that builds or asserts them.
- The list keeps the `search`, `muscle` and `source` filters and drops `equipment`, `level` and
  `category`.
- No index changes: none of the three indexes uses the five columns.
- `exercises.json` stays byte-identical as the published data; the import ignores the five fields.
- The migration's `Down` re-adds the five columns (`Level` and `Category` non-null with an
  empty-string default) and cannot restore values; `Up` discards the values on existing rows,
  including users' custom exercises in production. Accepted at Gate 1.
- An old query string carrying `equipment`, `level` or `category` is ignored by the API and
  dropped by the client's search validation, not answered 400.
- `docs/roadmap.md:84-85` is not changed.
- Definition of done (from the backlog row): a migration test showing the five columns gone; the
  list, detail and forms showing only the four fields; `POST /api/exercises` with a name and
  muscles only answering 201. Likely one human check: signed in against a migrated local
  database, the list, a catalog exercise's page and the create form show only the remaining
  filters and four fields.
- Backlog row 39 is deleted at Gate 3 once its checks pass; no other backlog row is in scope.
