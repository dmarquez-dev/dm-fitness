# Custom exercises

A signed-in user creates, edits and deletes their own custom exercises, with the catalog's fields, listed and searched alongside the seeded catalog and visible only to their owner.

## Context

Roadmap milestone 3 feature 2 (`docs/roadmap.md:60`), next in list order after the catalog (feature 1) and deployment (feature 10). Workout logging and programs both pick exercises from the catalog and the user's custom exercises, so they wait on this.

The catalog exists: `Exercise` (`src/DMFitness.Domain/Entities/Exercise/Exercise.cs`) is a read-only entity with no owner whose constructor requires `sourceId`, `name`, `level` and `category`; `ExerciseReadRepository` serves `GET /api/exercises` and `GET /api/exercises/{id}` (`src/DMFitness.Web/Features/Exercises/ExerciseEndpoints.cs`), behind the default-deny fallback policy; the client has `ExercisesPage`, `ExerciseDetailPage`, `exerciseApi.ts`, `exerciseQueries.ts`, and the four filter vocabularies in `src/DMFitness.Client/src/types/exercise.ts`. The command side of the CQRS plumbing (`ICommand`, `ICommandHandler`, `Dispatcher`, `ValidationBehavior`) exists, but no feature command does: this session adds the first commands and the first user-owned rows. The signed-in user is `ICurrentUser.Subject`, DM Auth's `sub` claim.

Two backlog rows are closed by this work because Gate 1 folded them in: make the name search case-insensitive in one place before users can enter names, and add the integration test that `GlobalExceptionHandler` answers a `DomainException` 400 and anything else 500. The Gate 1 decisions are in `discussion.md`.

The scope also covers `README.md` (items 36 to 38), whose opening line calls the catalog read-only and whose manual check lists the migrations a new database applies, and milestone 2's status line in `docs/roadmap.md` (item 39), which says the `DomainException` test row stays open.

## Definition of done

### Data and domain

1. `Exercise` has a nullable owner holding DM Auth's `sub`: null on every seeded catalog row, set on every custom one.
2. One new EF Core migration adds the owner column, makes `SourceId` nullable, keeps `SourceId` unique among catalog rows, and adds an index serving "catalog rows plus one owner's rows" ordered by name; it applies to a database already at `20261218233429_AddDataProtectionKeys` and its `Down` restores that schema.
3. On an empty database the seeder still inserts 876 catalog rows, each with a null owner, and a second run changes nothing.
4. A custom exercise is created through a domain method that takes an owner, a name, a level and a category, and optionally a force, a mechanic, an equipment, primary muscles, secondary muscles and instructions; another domain method replaces all of those fields except the owner.
5. A catalog exercise cannot be edited: the edit method raises `DomainException` on a row with no owner.
6. The domain raises `DomainException`, naming the field, for a blank name, a name longer than 100 characters after trimming, any enumerated value outside its vocabulary (item 7), more than 30 instruction steps, a blank instruction step or one longer than 1000 characters, and a muscle repeated within one list.
7. The vocabularies are defined once on the server and once in the client, each matching the values the seed file uses: level `beginner`, `intermediate`, `expert`; category `cardio`, `olympic weightlifting`, `plyometrics`, `powerlifting`, `strength`, `stretching`, `strongman`; force `pull`, `push`, `static`; mechanic `compound`, `isolation`; equipment the 12 values in `EXERCISE_EQUIPMENT`; muscles the 17 values in `EXERCISE_MUSCLES`.
8. A custom exercise's name is stored trimmed.

### API

9. `POST /api/exercises` creates a custom exercise owned by the caller and answers 201 with a `Location` header for `GET /api/exercises/{id}` and the exercise as `GET /api/exercises/{id}` returns it.
10. `PUT /api/exercises/{id}` replaces the caller's own custom exercise's fields and answers 200 with the updated exercise.
11. `DELETE /api/exercises/{id}` deletes the caller's own custom exercise and answers 204; a later `GET` of that id answers 404.
12. `PUT` and `DELETE` of a catalog exercise, of another user's custom exercise, of an id that does not exist, or of a malformed id answer 404 ProblemDetails, never 403, and change nothing.
13. `GET /api/exercises/{id}` of another user's custom exercise answers 404 ProblemDetails.
14. A `POST` or `PUT` body that breaks a rule of item 6, or that lacks a name, a level or a category, answers 400 ValidationProblem whose `errors` names every failing field, and nothing is written.
15. A `POST` or `PUT` whose trimmed name equals, ignoring case, the name of another custom exercise of the same owner answers 409 ProblemDetails and nothing is written; the same name as a catalog exercise or as another user's custom exercise is accepted, and a `PUT` that keeps an exercise's own name is accepted.
16. `GET /api/exercises` returns the catalog and the caller's own custom exercises and never another user's; an optional `source` parameter, `catalog` or `mine`, narrows it to one of the two, and any other value answers 400 ValidationProblem naming `source`.
17. Every exercise in the list and in the detail carries `isCustom`, true for a custom exercise and false for a catalog one.
18. The new operations appear in `/openapi/v1.json` under the `Exercises` tag, each with an operation name, a summary and its response status codes.
19. The three new operations need a signed-in user (401 otherwise) and `X-Requested-With: XMLHttpRequest` (400 otherwise), as every non-GET endpoint does.

### Search and errors (backlog rows folded in at Gate 1)

20. Name search is case-insensitive in one place, with no `ToLowerInvariant` in C# and `LOWER` in SQL disagreeing: a SQL Server integration test creates a custom exercise with a non-ASCII name and finds it by searching in a different case.
21. An integration test shows that a `DomainException` reaching `GlobalExceptionHandler` from an endpoint answers 400 ProblemDetails and that any other exception answers 500 ProblemDetails.

### Client

22. The exercises list marks every custom exercise with a visible "Custom" label, and the exercise detail page does the same.
23. The exercises list has a source filter (all, catalog, mine) that is kept in the URL as `source` and sent to the API.
24. A signed-in user can open a create form from the exercises list and an edit form from their own custom exercise's detail page; each has every field of item 4, chooses enumerated values from the client vocabularies, and on success shows the saved exercise's detail page.
25. The forms show each field error from a 400 next to its field, and a 409 on the name field, without losing what the user typed.
26. A custom exercise's detail page has a Delete action that asks for confirmation; confirming deletes it and returns to the list, and cancelling leaves it in place. A catalog exercise's detail page has neither Edit nor Delete.
27. The forms and the confirmation meet WCAG 2.2 AA: every control has a visible label, errors are tied to their fields and announced, focus moves to the first error on a failed submit and into and back out of the confirmation, and every target is at least 24 by 24 CSS pixels.
28. At a 360-pixel-wide viewport the list, the forms and the detail page need no horizontal scrolling.
29. Vitest covers the new API functions, the forms' validation and error display, the source filter and the delete confirmation; Playwright covers create, edit, delete and the source filter against the stubbed API.

### Checks and docs

30. `dotnet build src/DMFitness.sln` reports 0 warnings and 0 errors, and `dotnet test src/DMFitness.sln` reports 0 failed in both test assemblies.
31. `npm run build`, `npm run lint`, `npm test` and `npm run test:e2e` pass in `src/DMFitness.Client`.
32. `docs/roadmap.md` milestone 3's status line says features 1, 2 and 10 are done.
33. No changed file gains a line that cites a session record, except `docs/roadmap.md`'s status lines, which name the sessions that did each milestone's work, as six of its lines do at base.
34. At Gate 3, `.sir/backlog.md` loses three rows: the custom exercises row, the `DomainException` integration test row and the case-insensitive search row.
35. H1 (human check): on a 360-pixel-wide viewport, against local SQL Server and a local DM Auth, signed in, create a custom exercise, find it in the list under "mine" and by searching its name in a different case, edit it, delete it, and confirm that a second DM Auth user signed in on another browser profile does not see it in the list and gets "not found" at its URL.
36. `README.md`'s opening paragraph describes the exercise catalog together with a signed-in user's own custom exercises, instead of "a read-only exercise catalog".
37. `README.md`'s exercise catalog manual check lists `AddCustomExercises` among the migrations a new database applies.
38. `README.md` gains a custom exercises manual check that follows item 35 step by step, with the page, control and button names of `contracts/client-ui.md`.
39. `docs/roadmap.md` milestone 2's status line no longer says its feature 3 stays open in `.sir/backlog.md` (item 21 closes that row); it says feature 3 was done in this session.

## Scope

The `Exercise` entity and its EF mapping, one migration, the domain vocabularies, the first CQRS commands (create, update, delete) with their validators and handlers, the read side's owner filter, `source` parameter and `isCustom` field, the exercise endpoints, the integration and unit tests for all of it, the client's exercise types, API functions, queries, list, detail and form pages and their Vitest and Playwright tests, the roadmap status line, and the README's description and manual checks.

### Not in scope

- Exercise images (backlog: provenance and licence of free-exercise-db images).
- The OpenAPI paging metadata for `page` and `pageSize` (its own backlog row).
- What a delete does once workout sets reference an exercise: nothing references one yet, so delete is a hard delete, and workout logging decides (its own backlog row).

## Assumptions

| Question | Answer | Rung | Evidence |
|---|---|---|---|
| What are the enumerated vocabularies? | Measured from the seed's 876 records: level 3 values, category 7, force 3 plus null, mechanic 2 plus null, equipment 12 plus null, muscles 17 (the same 17 in primary and secondary); the client's four existing constants already hold the same level, category, equipment and muscle sets | 1 (measured) | `src/DMFitness.Infrastructure/Persistence/Seed/exercises.json`; `src/DMFitness.Client/src/types/exercise.ts:2-18` |
| Where does the client get the vocabularies? | From constants in `types/exercise.ts`, extended with force and mechanic; no read endpoint, because the set is fixed by the seed and the client already keeps four of the six there | 1 | `src/DMFitness.Client/src/types/exercise.ts:1` |
| How are field errors reported? | A FluentValidation validator per command answers 400 ValidationProblem with every failing field; the domain's `DomainException` is the invariant backstop, which `GlobalExceptionHandler` answers 400 | 2 (discipline) | backend discipline: commands have a validator that runs before the handler; `DomainException` reaching the handler maps to 400 |
| What does a duplicate name answer? | 409 ProblemDetails, through the result type's `Conflict` error | 2 (discipline) | backend discipline: expected failures use the result type; `Conflict` maps to 409 |
| What does a not-owned or catalog id answer on PUT, DELETE and GET? | 404 ProblemDetails, the same body as a missing id | 1 | `discussion.md` Decisions; `ExerciseEndpoints.cs` `ExerciseNotFound` |
| Field limits? | Name 1 to 100 characters after trimming (the column is 100; the longest seeded name is 58); at most 30 instruction steps of 1 to 1000 characters each (the seed's maxima are 24 steps and 744 characters) | 4 | `ExerciseConfiguration.cs` `NameMaxLength`; seed maxima measured with a scratch script |
| How is search made case-insensitive in one place? | `Name` gets the collation `Latin1_General_100_CI_AS_SC` (case-insensitive, accent-sensitive) in the migration, and the search compares without lowering either side; the same collation makes one owner's names unique ignoring case. On `localhost\Dev` (SQL Server 17.0.1125.2, server collation `SQL_Latin1_General_CP1_CI_AS`) the architect's temporary-table probe found `LIKE '%élan%'` matching "Élan" in both cases but not "Elan", and a second "ÉLAN SQUAT" for one owner refused with error 2601 | 1 (measured) | `contracts/server.md` §3; architect's `collation-probe.sql` run with `sqlcmd` |
| How is the owner stored? | `OwnerSubject nvarchar(255)`, collation `Latin1_General_100_BIN2`, so a `sub` is compared exactly; DM Auth issues a 36-character GUID | 3 (external) and 1 | OpenID Connect Core 1.0 §2 ("sub" at most 255 ASCII characters); `../dm-auth` `TokenService.cs:48` |
| How is owner name uniqueness enforced? | The create and update handlers check it and return `Conflict` (409); the filtered unique index `IX_Exercises_OwnerSubject_Name` backs it in the database, and two concurrent requests that both pass the check answer 500 for the second | 2 (discipline) and 4 | database discipline: "A uniqueness rule is enforced by a constraint, never by an application check alone"; `contracts/server.md` §3 |
| What is the list filter's name? | `source`, with values `catalog` and `mine` matched exactly; absent means both; any other value is a 400 | 4 | `discussion.md` Decisions (API); `contracts/http-api.yaml` |
| Does `Exercise` record edits? | It derives from `AuditableEntity` and `Update` sets `UpdatedAt`, a new nullable column | 2 (discipline) | backend-conventions §3: "Mutable entities record a last-modified timestamp updated whenever state changes" |
| Where does the owner come from? | The endpoint reads `ICurrentUser.Subject` and puts it in the command or query; no body carries it. This departs from `GetCurrentUserQueryHandler`, which reads `ICurrentUser` itself | 2 (discipline) | dotnet-guidelines §9.3 |
| What shape is a 400's `errors`? | A dictionary keyed by the camelCase field name, as `ExerciseEndpoints.cs:134` already writes it, not the discipline sample's list | 1 | `ExerciseEndpoints.cs:134`; dotnet-guidelines §9.4 |
| Does the catalog constructor apply the new rules? | No: 2 of the 876 seed records have a blank instruction step, so only `CreateCustom` and `Update` apply `ExercisePolicy` | 1 (measured) | architect's seed census over `exercises.json` |
| Can tasks build at the same time? | Two `dotnet` builds in one worktree cannot (shared `bin/` and `obj/`), so T1 to T4 run in order; a `dotnet` task can run beside an `npm` task; T5 to T7 run in order (shared build info and port 5173); T8 builds nothing. So T5 and T8 may run beside T1, and T6 and T7 beside T2 to T4 | 1 | `src/DMFitness.Web/DMFitness.Web.csproj` (no SPA coupling); `playwright.config.ts` |
| Can one task's injected defect show up in another task's checks? | No. C# injections (T1 to T3) are invisible to `npm` commands and TypeScript injections (T5, T6) to `dotnet`, and within each toolchain the tasks run in order; T4 and T7 inject nothing of their own | 1 | `manifest.json` criteria |

## Contracts

- [`contracts/http-api.yaml`](contracts/http-api.yaml): the five exercise operations, their bodies, statuses, the order of checks, `source`, `isCustom` and the error bodies.
- [`contracts/server.md`](contracts/server.md): the domain API (`ExerciseVocabulary`, `ExercisePolicy`, `PolicyResult`, `Exercise.CreateCustom` and `Update`), the response DTOs, the schema after `AddCustomExercises`, and the persistence test helpers.
- [`contracts/client.ts`](contracts/client.ts): the client types, vocabularies and limits, `exerciseApi`, and `exercisesQueryKey`.
- [`contracts/client-ui.md`](contracts/client-ui.md): routes, accessible names, messages, focus, target size and the 360-pixel layout.

## Open questions

None.
