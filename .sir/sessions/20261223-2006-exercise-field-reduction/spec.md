# Exercise field reduction

Reduce every exercise, catalog and custom alike, to name, instructions, primary muscles and
secondary muscles, in every layer from the schema to the client.

## Context

Exercises carry five attributes from the free-exercise-db data set (`Level`, `Category`,
`Force`, `Mechanic`, `Equipment`) that no planned v1 feature uses. `Level` and `Category` are
required, so a custom exercise cannot be created without inventing them. This session removes
them from the domain, the schema (a new migration), the seed import, the API and the client, and
adds fields back only when later work needs them. It is `.sir/backlog.md`'s row from
`20261222-2319-custom-exercises` that begins "Reduce exercises to name, instructions, primary
muscles and secondary muscles", chosen by the user for this session. Base: `main` at `ea354be`.

## Definition of done

1. The domain, application and web code hold no Level, Category, Force, Mechanic or Equipment member, validator or vocabulary list; `ExerciseVocabulary.Muscles` is kept and stays read-only.
2. A new migration `RemoveExerciseAttributes` drops exactly the five columns; the released migrations are byte-identical; the snapshot is regenerated and no model changes are pending.
3. A migration test shows the five columns gone at the latest migration.
4. Down re-adds the five columns (Level and Category NOT NULL filled with `''`, no default constraint left, the column set equal to the `AddCustomExercises` state); it cannot restore the values and the migration says so.
5. The seed import stores all 876 exercises on SourceId plus the four fields; `exercises.json` is byte-identical.
6. `POST /api/exercises` with a name and muscles only answers 201.
7. `PUT /api/exercises/{id}` with a name only answers 200.
8. A body carrying the retired members is accepted and those members are ignored.
9. The list and detail JSON carry only `id`, `name`, the four attributes where they apply, and `isCustom`.
10. The list keeps the `search`, `muscle` and `source` filters; `equipment`, `level` and `category` are ignored by the API, never answer 400, and are dropped by the client's search validation.
11. OpenAPI lists only the five list parameters (`search`, `muscle`, `source`, `page`, `pageSize`), and no exercise schema has a retired property.
12. 400 errors on a body are keyed only by `name`, `primaryMuscles`, `secondaryMuscles` and `instructions`.
13. The client list shows the search box and the Source and Muscle selects only; a list item shows the name and, for a custom exercise, the Custom marker only.
14. The detail page shows Primary muscles, Secondary muscles and Instructions, and no other attribute.
15. The create and edit forms show only the four fields; a create with only a name succeeds; the bodies sent carry exactly the four keys.
16. `dotnet build src/DMFitness.sln` reports 0 warnings and 0 errors; `dotnet test` passes; `npm run build`, `lint`, `test` and `test:e2e` pass.
17. The README's migration list and manual checks are updated; `docs/roadmap.md` is unchanged.
18. Human check (a), signed in against a local database migrated to `RemoveExerciseAttributes`: the Exercises list shows only the search box and the **Source** and **Muscle** selects, and each list item shows only its name, plus **Custom** on a custom exercise.
19. Human check (b), same state: Barbell Curl's page (`exercises.json` id `Barbell_Curl`, 1 record) shows **Primary muscles** biceps, **Secondary muscles** forearms and its 5 instructions, and nothing labelled Level, Category, Equipment, Force or Mechanic.
20. Human check (c), same state: **New exercise** shows only Name, Primary muscles, Secondary muscles and Instructions, and creating one with only a name opens its detail page.

The state the human checks need, and how it is produced: the local `DMFitness` database migrated
with the README's `dotnet ef database update` command, so that `__EFMigrationsHistory` ends with
`_RemoveExerciseAttributes`; DM Fitness's ClientId present in DMAuth's `Clients` table; the
stack started (API on 5080 answering `/health/ready`, DM Auth on 7259 serving
`/.well-known/openid-configuration`, the client on 5173 and DM Auth's client on 5174); one
**Sign in**.

## Scope

Every layer that holds the five attributes: entity and both constructors, `ExerciseMethods`,
`ExercisePolicy` validators, `ExerciseVocabulary` lists (keep `Muscles`), EF configuration, a new
migration and the regenerated snapshot, seed record and seeder, list criteria, query, handler
and repository filters, DTOs, create and update commands, mapping and validators, request bodies
and endpoint binding, client types, API module, list filters, detail page, form and router search
validation, every test that builds or asserts them, and the README's migration list and manual
checks.

### Not in scope

- `docs/roadmap.md`, which describes the free-exercise-db data set rather than the app (T6 checks it is byte-identical).
- `src/DMFitness.Infrastructure/Persistence/Seed/exercises.json`, which stays as published (T3 checks it is byte-identical).
- The three released migrations, which are history (T2 checks their six files are byte-identical).
- Index changes: none of the three indexes uses the five columns (T2 checks that Up changes nothing but the five columns).
- Restoring the dropped values on Down, which cannot be done.

## Assumptions

| Question | Answer | Rung | Evidence |
|---|---|---|---|
| Are retired body members ignored rather than answered with 400? | Ignored: System.Text.Json skips unmapped members by default, and the app adds only an enum converter. | repo | `src/DMFitness.Web/Program.cs:63-64` |
| Are the retired list parameters ignored once they are no longer bound? | Yes: a minimal API binds query values only to declared parameters, declared today at the handler's parameter list. | repo | `src/DMFitness.Web/Features/Exercises/ExerciseEndpoints.cs:148-158` |
| Does the seed import ignore the five JSON properties while the file stays unchanged? | Yes: it deserialises with web defaults into a record that will lack those members. | repo | `src/DMFitness.Infrastructure/Persistence/Seed/ExerciseSeeder.cs:21` |
| How are Level and Category re-added in Down? | NOT NULL, filled with `''` through a default that Down then drops, so no default constraint remains and the schema matches the `AddCustomExercises` state. Chosen at Gate 2 (D2) over a permanent named default. | discipline + repo | `disciplines/database.md:18`; `20261203003725_AddExerciseCatalog.cs:22`, `:28` (no default); `grep -c 'defaultValue'` prints 0 for each released migration `.cs` |
| Is a single migration that drops the columns in the same release acceptable, against the discipline's staged-drop rule? | Yes, one migration, chosen at Gate 2 (D1) over staging the drop across two sessions. The deploy stops the app pool before migrating and starts the new files after, so no old build reads the dropped columns; a code-only rollback after the migration would break. | discipline + repo | `disciplines/database.md:12`; `infra/scripts/deploy-dmfitness.ps1:23-28` |
| Does the README change? | Yes: Gate 1 exempted only `docs/roadmap.md`, and the README names the migrations and the retired filters in its manual checks. | repo | `README.md:212-214`, `:222`, `:230`, `:235` |
| What happens to `ExerciseSelectField.tsx`? | Deleted, unless something else imports it: its only importer is the form, for the five removed selects. | repo | `ExerciseForm.tsx:25`, `:197-225`; `grep -rl ExerciseSelectField src/DMFitness.Client/src` lists the form and the component itself |
| Where does the read-only vocabulary test go? | Re-pointed to `Muscles`: the only immutability test targets `Levels`. | repo | `tests/DMFitness.Tests.Unit/Domain/Policies/ExerciseVocabularyTests.cs:74` |
| Is the integration catalog the full seed? | Yes, 876 rows. | repo | `tests/DMFitness.Tests.Integration/Exercises/ExerciseCatalogApiTests.cs:21`; `grep -c '"id": '` on `exercises.json` prints 876 |
| Can two builds run at once? | Not two dotnet builds in one worktree (they share `obj/` and `bin/`), so T1, T2 and T3 are chained. npm shares no output with dotnet, so T4 runs beside the server chain and T5 follows T4. T6 builds nothing. | repo | Web csproj and `Directory.Build.props` carry no `Spa`, `npm` or `Exec`; `src/DMFitness.Client/tsconfig.app.json:24` |
| Does anything outside the tasks depend on the latest migration's name? | No: outside the migrations folder only the README and T3's integration tests name `AddCustomExercises`. | repo | Grep for `AddCustomExercises\|20261223002728` outside `.sir`, `bin`, `obj`, `node_modules` and the migrations folder |

## Contracts

- [`contracts/C-1-http-api.md`](contracts/C-1-http-api.md): the five exercise operations, list parameters, response and request bodies, and 400 keys.
- [`contracts/C-2-server-types.md`](contracts/C-2-server-types.md): the entity methods, vocabulary, DTOs, EF model and seeder that other tasks consume.
- [`contracts/C-3-schema.md`](contracts/C-3-schema.md): the `RemoveExerciseAttributes` migration's Up and Down and the column sets.
- [`contracts/C-4-client.md`](contracts/C-4-client.md): the client types, API module, router search and the three screens.

## Open questions

None outside the Gate 2 decisions.
