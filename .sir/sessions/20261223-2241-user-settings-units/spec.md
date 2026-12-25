# User settings: weight unit

Give each signed-in user a settings record whose first setting is the weight unit, `kg` or `lb`,
editable on the Account page, with a tested client helper that converts and formats a load stored
in kg in the user's unit.

## Context

The roadmap builds milestone 3 in order, and features 1, 2 and 10 are done (`docs/roadmap.md:52`).
This is feature 3, user settings starting with the kg/lb units preference (`docs/roadmap.md:61`),
and `.sir/backlog.md`'s row from `20261123-0700-product-vision` that begins "Add user settings
with a kg/lb units preference". The roadmap's units rule (`docs/roadmap.md:74-75`): kg/lb is a
per-user preference, every load is stored in kg and converted for display in the user's unit. No
load exists yet: workout logging is feature 4. The signed-in user is read through `ICurrentUser`,
whose `Subject` is DM Auth's `sub` claim; custom exercises are keyed by it in
`Exercise.OwnerSubject`. The Account page (`/account`, behind `RequireAuth`) shows the user's name
and email today. Base: `main` at `b64afc0`.

## Definition of done

1. The domain holds a per-user settings entity keyed by the DM Auth subject, whose weight unit is `kg` or `lb`; a subject or unit breaking the domain's rules cannot be stored on it (unit tests).
2. A new migration `AddUserSettings` creates the settings table with a unique subject and a weight unit column that the database restricts to `kg` and `lb`; the four released migrations' eight files are byte-identical; the model snapshot is regenerated and no model changes are pending.
3. A migration integration test shows the table, its columns, its unique index and its constraint at the latest migration, and shows that Down removes the table.
4. `GET /api/settings`, signed in, for a user with no settings record answers 200 with `{"weightUnit":"kg"}` and writes no row.
5. `PUT /api/settings` with `{"weightUnit":"lb"}` answers 200 with `{"weightUnit":"lb"}`, creates the caller's record on the first save and updates the same record on later saves; a following `GET /api/settings` answers `lb`.
6. `PUT /api/settings` whose `weightUnit` is a string other than exactly `kg` or `lb` (another word, another letter case, surrounding spaces, the empty string), `null`, or missing answers 400 ValidationProblem keyed only `weightUnit` and changes nothing. A `weightUnit` that is not a string or null fails the framework's body binding with a 4xx before validation and writes nothing; no test is required for it.
7. Settings are per user: one user's PUT never changes what another user's GET answers.
8. Both endpoints answer 401 to a signed-out request, and the PUT answers 400 without the app's `X-Requested-With` header, as every other non-GET endpoint does.
9. OpenAPI documents both operations under a `Settings` tag, with the settings body's `weightUnit` property.
10. The client's Account page shows a **Weight unit** section with `kg` and `lb` choices and the saved unit selected (`kg` for a user who never saved); choosing the other unit saves it with `PUT /api/settings` and the page then shows it selected; a failed save shows an error and leaves the saved unit selected. Signed in, the header's Main navigation links to the page as **Account**, after **Exercises** (Gate 2, D3).
11. The client has one conversion and display helper, with 1 lb = 0.45359237 kg exactly, that converts a kg load to the user's unit and back and formats it for display; Vitest covers both directions, the round trip and the formatting.
12. A Playwright spec, against the stubbed API with a stubbed signed-in session, opens the Account page, changes the unit to `lb`, sees the PUT carry `{"weightUnit":"lb"}`, and after a reload sees `lb` still selected.
13. `dotnet build src/DMFitness.sln` reports 0 warnings and 0 errors; `dotnet test` passes; `npm run build`, `lint`, `test` and `test:e2e` pass.
14. The README's migration lists and manual checks name `AddUserSettings` and the weight unit; `docs/roadmap.md`'s milestone 3 status line records feature 3 as done.
15. Human check, signed in against a local DM Auth and a local database migrated to `AddUserSettings`: the Account page, opened with the header's **Account** link, shows **Weight unit** with `kg` selected; choosing `lb` and reloading the page shows `lb` still selected; choosing `kg` again leaves `kg` selected after a reload.

The state the human check needs, and how it is produced: the local `DMFitness` database migrated
with the README's `dotnet ef database update` command, so that `__EFMigrationsHistory` ends with
`_AddUserSettings`; DM Fitness's ClientId present in DMAuth's `Clients` table; the stack started
by the orchestrator from the session worktree and a scratch copy of DM Auth's `main` (API on 5080
answering `/health/ready`, DM Auth on 7259 serving `/.well-known/openid-configuration`, the client
on 5173 and DM Auth's client on 5174); one **Sign in** by the user.

## Scope

A settings entity and its domain rules, an EF configuration, the `AddUserSettings` migration and
the regenerated snapshot, a repository, a get query and an update command with their validator,
`GET` and `PUT /api/settings`, the client's settings types, API module and queries, the Account
page's weight unit section, an **Account** link in the header, the conversion and display helper, their tests, a Playwright spec,
the README's migration lists and manual checks, and the roadmap's milestone 3 status line. At
Gate 3, `.sir/backlog.md`'s row from `20261123-0700-product-vision` that begins "Add user settings
with a kg/lb units preference" is deleted once its checks pass.

### Not in scope

- Any screen showing a load: none exists until workout logging (feature 4), which will use the helper.
- Creating a settings record at sign-in: a record is created by the first save.
- Settings other than the weight unit.
- The four released migrations, which are history.

## Assumptions

| Question | Answer | Rung | Evidence |
|---|---|---|---|
| What are the entity, table and column names? | Entity `UserSettings` (two-file split), table `dbo.UserSettings`, columns `Id`, `OwnerSubject`, `WeightUnit`, `CreatedAt`, `UpdatedAt`. | repo | `src/DMFitness.Domain/Entities/Exercise/Exercise.cs:118`; `ExerciseConfiguration.cs:47` |
| How is the subject stored? | `nvarchar(255)`, `Latin1_General_100_BIN2`, not null, unique index `IX_UserSettings_OwnerSubject`; the length is declared once, as `ExercisePolicy.OwnerSubjectMaxLength`. | repo | `src/DMFitness.Domain/Policies/ExercisePolicy.cs:19`; `ExerciseConfiguration.cs:16`, `:46-49` |
| How is the unit stored? | The string `kg` or `lb` in `nvarchar(2)` with the binary collation, so the check constraint `CK_UserSettings_WeightUnit` is case-sensitive. The discipline puts uniqueness in the schema and not "anything conditional on business meaning"; a closed value set is read as integrity, and DoD item 2 asks for it. | repo + discipline | `ExerciseVocabulary.cs:5`; `disciplines/database.md:30`, `:35` |
| How is the wire value kept exactly `kg`/`lb`? | No enum crosses the wire: the request is a `string?` compared ordinally by the policy, and the response carries the stored string, so the registered `JsonStringEnumConverter` (case-insensitive read, PascalCase write) never applies. | repo | `src/DMFitness.Web/Program.cs:63-64`; `ExerciseEndpoints.cs:435` |
| What shape do the domain rules take? | A policy plus a string vocabulary (`UserSettingsPolicy`, `WeightUnits`) and entity methods, as for exercises; no value object for a two-member set. | repo + judgment | `ExercisePolicy.cs:19`; `disciplines/backend.md:234` |
| Does GET write? | No: a query that answers `kg` when there is no row, read with `AsNoTracking`. | discipline | `disciplines/backend.md:179` |
| How does PUT create or update? | One command: look up the caller's record; create and add it if absent, otherwise change its unit; one save; 200 both ways. Saving the unit already saved changes nothing stored. | repo | `UpdateExerciseCommandHandler.cs:33`, `:63` |
| What happens when two first saves race? | The second insert fails on the unique index (2601) and answers 500; nothing catches it. The client never sends a second save while one is in flight. | repo | `.sir/sessions/20261222-2319-custom-exercises/contracts/server.md:243-244` |
| What happens to unknown body members, an owner among them? | Ignored, never 400; the owner comes only from the session. | repo | `src/DMFitness.Web/Features/Exercises/Requests/ExerciseRequest.cs:5` |
| What are the endpoint group, tag and operation ids? | `/api/settings`, `WithTags("Settings")`, `getSettings` and `updateSettings`, mapped beside the exercise endpoints. | repo | `ExerciseEndpoints.cs:55`, `:87`; `Program.cs:119` |
| What runs first on a PUT, anti-forgery or sign-in? | Anti-forgery: a PUT without `X-Requested-With` answers 400 whatever its session. | repo | `src/DMFitness.Web/Program.cs:104-105` |
| How does the client cache the settings? | Query key `['settings']`; a successful PUT's response is written into that query's data rather than invalidating it, so the page shows the saved unit without a refetch. This departs from the frontend discipline's "Invalidate related queries on mutation success"; TanStack Query documents writing a mutation's response into the cache as its own pattern. | repo + discipline + external | `exerciseQueries.ts:9`; `disciplines/frontend.md:129`; https://tanstack.com/query/latest/docs/framework/react/guides/updates-from-mutation-responses |
| What is the Account page control? | A `fieldset` with legend **Weight unit** and two native radios, **Kilograms (kg)** and **Pounds (lb)**, saving on change with no Save button. | judgment + discipline | `src/DMFitness.Client/src/pages/AccountPage.tsx:12`; `disciplines/frontend.md:25` |
| What do the page's messages say? | `Loading settings...`, `Could not load your settings. Try again later.`, `Weight unit saved.`, `Could not save your weight unit. Try again later.` | repo | `ExercisesPage.tsx:119`; `ExerciseDeleteDialog.tsx:69` |
| What is the helper? | `src/units/weight.ts`: `KILOGRAMS_PER_POUND = 0.45359237`, `fromKilograms`, `toKilograms`, `formatWeight`; display rounds to at most two decimals, half away from zero, no grouping, never `-0`, `RangeError` for a non-finite value. The repository has no utilities folder, so the folder is a choice. | judgment | Measured at spec in Node 24 (T4's criteria record each value) |
| Can two builds run at once? | Not two dotnet builds in one worktree (shared `obj/` and `bin/`), so T1, T2 and T3 are chained. The client shares no output with dotnet, so T4, T5 and T6 run beside them, chained because they share `tsc -b` build info and port 5173. T7 builds nothing. | repo | `src/DMFitness.sln:6-16` (no client project); `src/DMFitness.Client/tsconfig.app.json:3`; `playwright.config.ts:17` |
| Which existing tests break when `AddUserSettings` becomes the latest migration? | Two, which assert the latest migration is `RemoveExerciseAttributes`; T3 owns them. The OpenAPI tests check paths with `Contain`, and the e2e Account test keeps passing because the name and email list is unchanged. | repo | `ExerciseSchemaTests.cs:65`; `RemoveExerciseAttributesMigrationTests.cs:198`; `OpenApiTests.cs:39-40`; `tests/e2e/auth.spec.ts:124-131` |

## Contracts

- [C-1 Settings HTTP API](contracts/C-1-http-api.md)
- [C-2 User settings schema and migration](contracts/C-2-schema.md)
- [C-3 Client types](contracts/C-3-client-types.ts)
- [C-4 Account page: Weight unit section](contracts/C-4-client-ui.md)

## Open questions

None.
