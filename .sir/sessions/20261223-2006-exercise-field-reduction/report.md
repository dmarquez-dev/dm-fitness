sir-sdlc 1.0.62 — Gate 3 report — 20261223-2006-exercise-field-reduction

**Decisions needed:** none blocking — E1 was resolved during implementation with no deferred action; Gate 3 asks a disposition on 1 finding in section 4.

## 2. Acceptance criteria

72 criteria across 6 tasks, 72 met (`validate.mjs criteria` over `manifest.json`).

- **T1** · backend · 10 criteria · 10 met
- **T2** · database · 10 criteria · 10 met
- **T3** · test · 22 criteria · 22 met
- **T4** · frontend · 13 criteria · 13 met
- **T5** · test · 12 criteria · 12 met
- **T6** · architecture · 5 criteria · 5 met

Not met: none.

Demonstrations: 35 criteria rest on a demonstration, in 33 rows below (T3 C15 and C19 share one injection run, and T3 C16 and C17 share another). Each row is in its review file's words.

- **T1 C6** · met · injected defect: `ExerciseMethodsTests.cs:176` calls `CreateCustom(Owner, "  Plank  ", [], [], [])` and asserts the name is `Plank` and all three lists are empty; the implementer's primary-muscle empty check injected after the single `Require(ExercisePolicy.ValidateOwnerSubject(ownerSubject));` line in `CreateCustom` turned it red with a DomainException.
- **T1 C7** · met · injected defect: `CreateExerciseCommandValidatorTests.cs:30` validates `NameOnly` (owner and name, every list null) and asserts `result.Errors` is empty; the implementer's `PrimaryMuscles` NotNull rule appended to the constructor turned it red.
- **T1 C8** · met · injected defect: `UpdateExerciseCommandValidatorTests.cs:32` validates id, owner and `NameOnly` and asserts `result.Errors` is empty; the same NotNull rule appended to `UpdateExerciseCommandValidator.cs` turned it red.
- **T1 C9** · met · injected defect, reviewer-reproduced: `CreateExerciseCommandValidatorTests.cs:81` asserts `HaveCount(4)` and an equivalent set of the four property names, and its name says four; the reviewer deleted the single SecondaryMuscles rule and the filtered test went red with "Expected result.Errors to contain 4 item(s), but found 3", then restored the file (sha256 `ebb0d091...cac5ac4` before and after) and the suite was green.
- **T1 C10** · met · injected defect: `ExerciseVocabularyTests.cs:19` casts `Muscles` to `ICollection<string>`, calls `Add("wings")`, and asserts a `NotSupportedException` and `HaveCount(17)`; the implementer's `List<string>` initializer with the same 17 entries turned it red with "found <null>".
- **T2 C3** · met · red step (startRef half, from the report): After the change: "No changes have been made to the model since the last migration." and `exit=0`. The startRef half comes from the implementer's before-generation run: exit 1, "Changes have been made to the model since the last migration."
- **T3 C3** · met · reviewer-reproduced: `ExerciseSchemaTests.cs:50` migrates an empty database to latest in InitializeAsync, then asserts the nine names equal C-3 line 42. Injection: deleted `migrationBuilder.DropColumn(name: "Equipment", table: "Exercises");` from Up; failure `ExerciseSchemaTests.cs:1135`: "Expected columnNames to be a collection with 9 item(s), but {… "Equipment" …}".
- **T3 C5** · met · reviewer-reproduced: `RemoveExerciseAttributesMigrationTests.cs:49` compares `ReadColumnsAsync` output (name, type, max length, nullability, collation) with `BeEquivalentTo` against the reference database; position-independent. Injection: Down's `AlterColumn<string>(name: "Level", …)`: `nullable: false,` → `nullable: true,`; failure `RemoveExerciseAttributesMigrationTests.cs:75`: "Expected property actualColumns[6].IsNullable to be False, but found True".
- **T3 C6** · met · reviewer-reproduced: Line 102 asserts 876 rows equal to the seed field for field, and `Level == ""` and `Category == ""` on every row. Injection: Down's `AddColumn<string>(name: "Level", …)`: `defaultValue: "")` → `defaultValue: "unknown")`; failure `:139`, the `OnlyContain(… == String.Empty …)` assertion failed.
- **T3 C7** · met · reviewer-reproduced: Line 148 asserts both default lists are empty; `grep -c 'defaultValue'` prints 0 for each of the three released migrations (control: 2 for RemoveExerciseAttributes). Injection: deleted Down's whole `migrationBuilder.AlterColumn<string>(name: "Level", … oldDefaultValue: "");`; failure `:168`: "Expected actualDefaults to be empty, but found … {"DF__Exercises__Level__4F7CD00D on Level"}".
- **T3 C8** · met · reviewer-reproduced: Line 172 re-migrates to latest after the Down and asserts the applied list ends with RemoveExerciseAttributes, the column names equal `LatestColumnNames`, and 876 rows. Injection: deleted Down's `migrationBuilder.AddColumn<string>(name: "Mechanic", table: "Exercises", type: "nvarchar(50)", maxLength: 50, nullable: true);`; failure `:180`, the re-migrate: SqlException "ALTER TABLE DROP COLUMN failed because column 'Mechanic' does not exist" (the Down itself succeeded).
- **T3 C9** · met · reviewer-reproduced: `ExerciseSeedingTests.cs:179` asserts `HaveCount(876)` and strict-order field equality on the five fields; 876 counted by `grep -c '"id": '` and by a JSON parse. Injection: swapped `record.PrimaryMuscles!,` and `record.SecondaryMuscles!,` in `CreateExercise`; failure `ExerciseSeedingTests.cs` `BeEquivalentTo(expected, WithStrictOrdering)`: "Expected property actual[0].PrimaryMuscles to be a collection with 1 item(s), but found an empty collection".
- **T3 C11** · met · reviewer-reproduced: `CustomExerciseApiTests.cs:98` posts `{name, primaryMuscles:["biceps"]}` and asserts 201. Injection: added `RuleFor(command => command.Instructions).NotNull();` to the create validator; failure `CustomExerciseApiTests.cs:116`: "Expected … Created {201}, but found … BadRequest {400}".
- **T3 C12** · met · reviewer-reproduced: `CustomExerciseApiTests.cs:127` PUTs `{name}` to the caller's own custom exercise and asserts 200. Injection: added `RuleFor(command => command.PrimaryMuscles).NotNull();` to the update validator; failure `CustomExerciseApiTests.cs:146`: "Expected … OK {200}, but found … BadRequest {400}".
- **T3 C13** · met · reviewer-reproduced: `RetiredExerciseFieldsTests.cs:23` posts all five retired members with `not-a-*` values and asserts 201. Injection: added `[System.Text.Json.Serialization.JsonUnmappedMemberHandling(System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow)]` above `public sealed record ExerciseRequest(`; failure `RetiredExerciseFieldsTests.cs:43`: "Expected … Created {201}, but found … InternalServerError {500}" (500 under injection, not 400; the test went red).
- **T3 C14** · met · reviewer-reproduced: `ExerciseCatalogApiTests.cs:178` walks every catalog page and asserts each item's members are exactly the four. Injection: `bool IsCustom);` → `bool IsCustom)\n{\n\tpublic string Level { get; } = string.Empty;\n}` in `ExerciseSummaryDto`; failure `ExerciseCatalogApiTests` `AllSatisfy`: "Expected MemberNames(item) to be a collection with 4 item(s), but {…, "level"}".
- **T3 C15, C19** · met · reviewer-reproduced: C15, `ExerciseCatalogApiTests.cs:223` asserts a catalog detail has exactly the six members; C19, the `OpenApiTests.cs` theory walks every `$ref` from the createExercise body and the getExercise and listExercises 200 responses and asserts none of the five retired names appears. Injection (one run for both): the same body added to `ExerciseDto`; failure `ExerciseCatalogApiTests.cs:245` failed (7 members, `"level"` among them); `OpenApiTests.cs:240` getExercise row: "… to not contain {"level", …}, but found {"level"}"; the createExercise-body and listExercises rows passed, as neither schema is ExerciseDto.
- **T3 C16, C17** · met · reviewer-reproduced: C16, `RetiredExerciseFieldsTests.cs:77` sends the exact query and asserts 200 and totalCount 53; JSON parse gives 53 biceps records and 0 for biceps, barbell, expert and cardio together; C17, `RetiredExerciseFieldsTests.cs:104`, theory row `equipment=dumbbell`, asserts 200 and 876; JSON parse gives 123 dumbbell records. Injection (one run for both): added parameter `string? equipment,` after `string? pageSize,` and guard `if (equipment is not null) { errors[nameof(equipment)] = ["equipment is retired."]; }`; failure `ListExercises_WithRetiredParametersBesideMuscle_FiltersOnTheMuscleAlone` and the `equipment=dumbbell` row of `ListExercises_WithOnlyARetiredParameter_ReturnsTheWholeCatalog` both: "Expected … OK {200}, but found … BadRequest {400}"; the other four theory rows passed.
- **T3 C18** · met · reviewer-reproduced: `OpenApiTests.cs:150` asserts the query parameter names are exactly `search, muscle, source, page, pageSize`. Injection: added parameter `string? level,` and doc `/// <param name="level">\n///\t\tUnused.\n/// </param>`; failure `OpenApiTests.cs:166`: "… to be a collection with 5 item(s), but {"search", "muscle", "source", "page", "pageSize", "level"}".
- **T3 C20** · met · reviewer-reproduced: `CustomExerciseValidationTests.cs:50` asserts 400 and errors keys exactly `name, primaryMuscles, secondaryMuscles, instructions`. Injection: deleted `RuleFor(command => command.SecondaryMuscles).SatisfiesPolicy(ExercisePolicy.ValidateSecondaryMuscles);`; failure `CustomExerciseValidationTests.cs:68`: "… to be a collection with 4 item(s), but {"name", "primaryMuscles", "instructions"}".
- **T4 C6** · met · injected defect, reviewer-reproduced: ExercisesPage.test.tsx:161 renders the plain URL and the URL with the three extra keys and asserts every list call `toStrictEqual`s `{ muscle: 'biceps', page: 1, pageSize: 20 }`; the named injection in `validateExercisesSearch` turns it red (`1 failed | 22 passed (23)`).
- **T4 C7** · met · injected defect: `getAllByRole('combobox')` has length 2 and indexes 0 and 1 are the Source and Muscle elements by identity; an injected third `ExerciseFilterSelect` labelled Level fails it with length 3.
- **T4 C8** · met · injected defect: The catalog item's `textContent` is exactly `'Barbell Curl'`; an injected primary-muscles line fails it with `Barbell Curlbiceps`.
- **T4 C9** · met · injected defect: The `curl` fixture has no `term` and exactly three level-2 headings Primary muscles, Secondary muscles, Instructions by identity, naming no removed attribute; an injected `<dt>Level</dt>` fails it with length 1.
- **T4 C10** · met · injected defect: 0 comboboxes, textboxes `[Name, Instructions]`, groups `[Primary muscles, Secondary muscles]`, each by length plus identity, naming no removed attribute; an injected select labelled Level fails it.
- **T4 C11** · met · injected defect: Name-only submit; `create.mock.calls[0][0]` `toStrictEqual`s `{ name, primaryMuscles: [], secondaryMuscles: [], instructions: [] }`; `force: null` injected at the single `await onSave(input)` site fails it.
- **T4 C12** · met · injected defect, reviewer-reproduced: ExerciseEditPage.test.tsx:84 loads `myPress` with values in all four fields, saves unchanged, asserts the body `toStrictEqual`s exactly those four values; an injected extra `id` key at the single `mutationFn` site reddens it (`2 failed | 5 passed (7)`).
- **T5 C7** · met · reviewer-reproduced: exercises.spec.ts:278 calls `expectAccessibleNames(...getByRole('combobox'), ['Source','Muscle'])`, exact count first, then each name in order. Injection c7: `<ExerciseFilterSelect label="Level" options={['beginner', 'intermediate', 'expert']} value="" onChange={() => {}} />`; failure at :161 from :278: `toHaveCount Expected: 2 Received: 3`.
- **T5 C8** · met · reviewer-reproduced: exercises.spec.ts:355-357 assert the item lists of the Primary muscles, Secondary muscles and Instructions sections for Barbell Curl. Injection c8: removed the whole `{exercise.secondaryMuscles.length > 0 ? (<HeadedList heading="Secondary muscles" .../>) : null}` block; failure at :356: `Expected ["forearms"]`, `Received []`.
- **T5 C9** · met · reviewer-reproduced: exercises.spec.ts:370 asserts `getByRole('term')` has count 0, then the level-2 headings are exactly the three names; the census still holds. Injection c9: `<dl><dt>Level</dt><dd>beginner</dd></dl>`; failure at :370: `getByRole('term')` `Expected: 0 Received: 1`.
- **T5 C10** · met · reviewer-reproduced: custom-exercises.spec.ts:347-349 assert `writes` `toEqual` a single POST whose body is `NAME_ONLY_INPUT` `{name:'Wall Sit', primaryMuscles:[], secondaryMuscles:[], instructions:[]}`. Injection c10: `await onSave(input)` → `await onSave({ ...input, force: null } as ExerciseInput)`; failure at :347 `toEqual`: extra `"force": null`.
- **T5 C11** · met · reviewer-reproduced: Same test: :344 lands on `/exercises/${CREATED_ID}`, :345 the heading, :346 `Custom` visible. Injection c11: `primaryMuscles: muscles,` → `primaryMuscles: muscles.refine((list) => list.length > 0, { error: 'Choose a primary muscle.' }),`; failure at :344 (`expectAtPath`, from :265): stayed on `http://localhost:5173/exercises/new`.
- **T5 C12** · met · reviewer-reproduced · amended (A1: the demonstrator also sets `level` in `listQuery` before `query.toString()`, since `listQuery` serialises only the `LIST_PARAM_ORDER` keys): :327 compares the list request's query string exactly and fails under the amended two-part injection: in `validateExercisesSearch`, after the page line, `if (typeof raw.level === 'string') (search as Record<string, unknown>).level = raw.level`; in `listQuery`, before `query.toString()`, `const extra = (params as Record<string, unknown>).level` and `if (typeof extra === 'string') query.set('level', extra)`. The test "a retired filter key in the URL is neither requested nor kept ..." (from :318) failed at :327: expected `"?muscle=biceps&page=1&pageSize=20"`, received `"?muscle=biceps&page=1&pageSize=20&level=expert"`.

Every row lives in `reviews/T1.md` to `reviews/T6.md`.

**Coverage**, as mapped at Gate 2, amended where an amendment changed a contract, and checked at Gate 3: 17 definition-of-done rows met and 14 contract-operation rows called or applied (none `not called`; A1 changed `manifest.json`, not a contract). Exceptions:

- **Items 18–20** · uncovered at Gate 2, D4: human checks at Gate 3 · decided by human checks H1, H2 and H3 below.

**Limits:** none — every verification command ran in the worktree.

**Human checks.** Gate 1 listed one human check; Gate 2's D4 split it into H1–H3 (items 18–20), and H4 is added because T4's reviewer returned it as a human observation.

The stack is already running, started by the orchestrator in this phase: the DM Fitness API (`dotnet run --project C:/Users/dmarq/Development/Repos/dm-fitness/.claude-worktrees/20261223-2006-exercise-field-reduction/src/DMFitness.Web`, answering `/health/ready` on 5080) and client (`npm --prefix C:/Users/dmarq/Development/Repos/dm-fitness/.claude-worktrees/20261223-2006-exercise-field-reduction/src/DMFitness.Client run dev`, on 5173), both from the session worktree, and DM Auth's API (7259) and client (5174) from a copy of `../dm-auth` `main` at `fbd489c` unpacked into scratch. **Real data:** the local `DMFitness` database on `localhost\Dev` was migrated to `RemoveExerciseAttributes` in this phase, which dropped the five columns and their values from its 876 catalog rows (it held no custom exercise); H3 adds one custom exercise to it. The orchestrator stops all four processes after your answers and before the worktree is removed. After the merge, the same checks run from the main checkout with `dotnet run --project src/DMFitness.Web` and `npm --prefix src/DMFitness.Client run dev`.

- **H1** · the list (item 18)
  1. Open `http://localhost:5173` and select **Sign in** once; sign in at DM Auth and you come back to DM Fitness.
  2. Select **Exercises** in the header.
  3. Pass: the only controls are **Search exercises** with its button, **Source** and **Muscle**; each list item shows only its name. Fail: any Level, Category, Equipment, Force or Mechanic control, or anything beside a catalog item's name.
- **H2** · Barbell Curl's detail page (item 19)
  1. On the list, type `Barbell Curl` in **Search exercises**, select **Search**, then select **Barbell Curl**.
  2. Pass: **Primary muscles** biceps, **Secondary muscles** forearms and its 5 instructions, and nothing labelled Level, Category, Equipment, Force or Mechanic. Fail: any of those labels, or a missing section.
- **H3** · the New exercise form (item 20)
  1. Select **Exercises**, then **New exercise**.
  2. Pass: the form shows only **Name**, **Primary muscles**, **Secondary muscles** and **Instructions**, in that order.
  3. Enter only a **Name**, such as `Gate 3 Wall Sit`, and select **Create exercise**.
  4. Pass: its detail page opens and shows **Custom**. Fail: a validation error, or the form stays open.
- **H4** · the filter grid (added: T4's human observation, `ExercisesPage.tsx:101`)
  1. On `/exercises`, open the browser's developer tools and switch to a 390-pixel-wide viewport, then widen past 640 pixels (`sm`).
  2. Pass: at 390 pixels **Source** and **Muscle** stack cleanly; at `sm` and up they sit side by side in two columns with no empty gap where the removed selects were. Fail: a gap, an empty column, or overlapping controls.

Still open in `.sir/backlog.md` from earlier sessions, neither reachable from this local stack:

- **Production CORS trailing slash** (asked by `20261222-2119-dm-auth-endpoints-adoption`): check on the production VM, in a maintenance window, that a client origin ending in `/` stops the API as `docs/deployment.md` §11.4 says. Needs production; not runnable here.
- **Delete confirmation focus on a touch device** (asked by `20261222-2319-custom-exercises`): on a physical phone or tablet against the deployed site, open a custom exercise, tap **Delete**, then the dimmed backdrop and the dialog's text; pass is the dialog staying open with focus on **Cancel**. Needs a device and the deployed site; not runnable here.

## 3. What ran

- **T1** · sir-backend-engineer, then sir-reviewer · backend · opus / opus · 1 review · 0 rounds · 0 redispatches · 719cda6
- **T2** · sir-database-engineer, then sir-reviewer · database · opus / opus · 1 review · 0 rounds · 0 redispatches · 6aecdd9
- **T3** · sir-test-engineer, then sir-reviewer · test · opus / opus · 1 review · 0 rounds · 0 redispatches · 1020143
- **T4** · sir-frontend-engineer, then sir-reviewer · frontend · opus / opus · 1 review · 0 rounds · 0 redispatches · 3c34978
- **T5** · sir-test-engineer, then sir-reviewer · test · opus / opus · 2 reviews (the second a re-check of criterion 12 after A1, amendment-caused) · 0 rounds · 0 redispatches · 4fc368a
- **T6** · sir-architect, then sir-reviewer · architecture · opus / opus · 1 review · 0 rounds · 0 redispatches · 8e93bda

Also dispatched: sir-architect (opus) for the decomposition, and sir-git (haiku) for `init-session` and the six task commits.

**Amendments:** 1.

- **A1** · `manifest.json` · authorised by E1 · before: T5 criterion 12 demonstrator: inject into T4's `validateExercisesSearch` a copy of a raw `level` string into its result. · after: that injection plus, in T4's `listQuery` (exerciseApi.ts:10), setting `level` on the query before `query.toString()` (:18), since `listQuery` serialises only the `LIST_PARAM_ORDER` keys (:6).

**Change surface:** `ea354be..4fc368a` (`git merge-base main refactor/exercise-field-reduction` to the branch tip), 6 commits, 74 files changed, 1872 insertions, 2291 deletions. The full diff is `git diff ea354be..4fc368a`. Under PR mode GitHub performs the merge after this gate, so there is no local merged tree to compare.

## 4. Advisory findings

Contract gaps: 1

- `src/DMFitness.Infrastructure/Persistence/Migrations/20261223212416_RemoveExerciseAttributes.cs:43-101`: Down does not restore the columns' original positions: `AddColumn` adds each column at the end of the table, so after Down the five columns come after `UpdatedAt` rather than where they were. C-3:33 compares name, type, max length, nullability and collation, not position, so the criteria are unaffected (T2's review; T3's Down test compares by name).

Test and CI concerns: 4, in `reviews/T3.md`, `reviews/T4.md` and `reviews/T5.md`.

## 5. Metrics

- **userInteractions** · 4 — Gate 1, Gate 2, E1 and this gate, the closeout question inside it
- **escalationsRaised** · 1 — E1, raised by T5's reviewer over criterion 12's demonstrator during implementation
- **reviewRounds** · 0 — the sum of section 3's rounds; T5's re-check after A1 is amendment-caused and not counted
