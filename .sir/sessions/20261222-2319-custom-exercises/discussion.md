# Custom exercises

A signed-in user can create, edit and delete their own custom exercises, with the same fields as
the seeded catalog, listed and searchable alongside the catalog and visible only to their owner.
This is roadmap milestone 3 feature 2 (`docs/roadmap.md:60`), the backlog row at
`.sir/backlog.md:8`.

## Context

- The request was "continue with feature work toward v1/MVP now that DM Auth integration is
  complete". `docs/roadmap.md:52` reads milestone 3 **In progress, features 1 and 10 done**, and
  features are built in list order, so feature 2 is next. Workout logging (`.sir/backlog.md:10`)
  and programs (`:13`) both pick exercises from the catalog and the user's custom exercises.
- The catalog exists (session `20261202-2126-exercise-catalog`): `Exercise` in
  `src/DMFitness.Domain/Entities/Exercise/Exercise.cs`, a read-only entity with no owner whose
  constructor requires `sourceId`, `name`, `level` and `category` and throws `DomainException`
  otherwise (`Exercise.cs:46-49`); `ExerciseReadRepository`, `ListExercisesQuery`,
  `GetExerciseQuery`; `GET /api/exercises` and `GET /api/exercises/{id}` in
  `src/DMFitness.Web/Features/Exercises/ExerciseEndpoints.cs`, protected by the default-deny
  fallback policy; and the client's `ExercisesPage`, `ExerciseDetailPage`, `exerciseApi.ts` and
  `exerciseQueries.ts`. That session's discussion said the schema leaves room for an owner column
  without adding one.
- Migrations at base `a493bbc`: `20261203003725_AddExerciseCatalog` and
  `20261218233429_AddDataProtectionKeys` (`git ls-files` over
  `src/DMFitness.Infrastructure/Persistence/Migrations/`).
- The command side of the CQRS plumbing exists (`ICommand`, `ICommandHandler`, `Dispatcher`,
  FluentValidation's `ValidationBehavior` in `src/DMFitness.Application/Common/Behaviors/`), but
  no feature command is implemented yet: this session adds the first ones and the first
  user-owned rows.
- The signed-in user is read through `ICurrentUser`
  (`src/DMFitness.Application/Common/Interfaces/ICurrentUser.cs`), whose value is DM Auth's `sub`
  claim (`src/DMFitness.Web/Common/Authentication/HttpContextCurrentUser.cs:20`).
- `GlobalExceptionHandler` maps `DomainException` to 400 and anything else to 500
  (`src/DMFitness.Web/Common/Errors/GlobalExceptionHandler.cs:46-48`). `.sir/backlog.md:6` asks
  the first session that adds an endpoint raising one to cover it with an integration test.
- `.sir/backlog.md:24` asks that the catalog name search be made case-insensitive in one place
  before custom exercises allow user-entered names: `ExerciseReadRepository.cs:111-116` lowers the
  term with `ToLowerInvariant` in C# and the column with `LOWER` in SQL.
- Under PR mode, preflight reported `gh` ready and no CLAUDE.md or auto-memory override lines.

## Decisions

- Track: Standard (Gate 1). Branch `feat/custom-exercises`.
- Storage: one `Exercises` table with a nullable owner column (null for a seeded catalog row, the
  owner's DM Auth `sub` for a custom one) and an index serving "catalog plus mine"; `SourceId`
  becomes optional for custom rows while staying unique for catalog rows. One EF Core migration.
  The seeder keeps working unchanged.
- Domain: `Exercise` gains a way to create a custom exercise for an owner and domain methods to
  edit it; catalog rows stay read-only. Invalid values raise `DomainException`.
- Fields: a custom exercise requires a name, a level and a category; force, mechanic, equipment,
  primary and secondary muscles and instructions are optional. Level, category, force, mechanic,
  equipment and muscles are chosen from the values the seeded catalog already uses, not free text;
  name and instructions are free text. The spec phase measures that value set from the seed file
  and settles where the client gets it (for example a read endpoint, or a shared constant list).
- Names: unique among one owner's custom exercises, case-insensitively; a custom name may repeat a
  catalog name or another user's.
- API, through new CQRS commands and the existing dispatcher: `POST /api/exercises` creates,
  `PUT /api/exercises/{id}` edits and `DELETE /api/exercises/{id}` deletes the caller's own
  exercise. The list and the get return the catalog plus the caller's own exercises; a list filter
  narrows to catalog only or mine only. Editing or deleting a catalog exercise or another user's,
  or getting another user's, answers 404, never 403. Responses distinguish a custom exercise from a
  catalog one.
- Delete is a hard delete: nothing references an exercise yet, and workout logging
  (`.sir/backlog.md:10`) decides what a delete does once sets point at one.
- Search: make the name search case-insensitive in one place, closing `.sir/backlog.md:24`, with
  the SQL Server integration test that row asks for.
- Errors: add the `.sir/backlog.md:6` integration test that `GlobalExceptionHandler` answers a
  `DomainException` 400 ProblemDetails and any other exception 500, closing that row.
- Client: mobile-first, WCAG 2.2 AA create and edit forms, delete with a confirmation, a visible
  "Custom" marker, and a catalog/mine filter on the exercises list, with Vitest and Playwright
  coverage.
- Docs: `docs/roadmap.md` milestone 3 status marks feature 2 done; `.sir/backlog.md:8` is closed
  at Gate 3.
- Out of scope: exercise images (`.sir/backlog.md:7`) and the OpenAPI paging metadata
  (`.sir/backlog.md:23`).
- Models: implementers and the reviewer on opus, `sir-git` on haiku.
- One human check at Gate 3: on a phone-width viewport against local SQL Server and a local DM
  Auth, signed in, create a custom exercise, find it in the list and by search, edit it, delete it,
  and confirm a second user cannot see it.
