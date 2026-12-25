sir-sdlc 1.0.62 — Gate 3 report — 20261223-2241-user-settings-units

**Decisions needed:** none blocking — Gate 3 asks a disposition on 3 findings in section 4; the one escalation, E1, was resolved in the implement phase with no deferred action.

## 2. Acceptance criteria

139 criteria, 139 met. Every row lives in `reviews/<task-id>.md`.

- **T1** · backend · 35 criteria · 35 met
- **T2** · database · 10 criteria · 10 met
- **T3** · test · 30 criteria · 30 met
- **T4** · frontend · 14 criteria · 14 met
- **T5** · frontend · 29 criteria · 29 met
- **T6** · test · 15 criteria · 15 met
- **T7** · architecture · 6 criteria · 6 met

**Not met:** none.

**Amended:** T3 C5, by A1 (E1). Its demonstration changed from `maxLength: 3` alone to `type: "nvarchar(3)", maxLength: 3`, because the explicit `type` sets the column.

**Demonstrations:** 74 criteria rest on one, in 71 rows. Three pairs in T3 share one injection run.

- **T1 C6** · met · injected defect: Adding "st" to `All` in WeightUnits.cs turned `All_WhenRead_HoldsKilogramsThenPounds` red.
- **T1 C7** · met · injected defect: The criterion's own `List<string>` initializer turned `All_WhenCastToMutableCollection_CannotBeChanged` red ("found <null>").
- **T1 C8** · met · injected defect: An `lb` rejection as the first statement of `ValidateWeightUnit` turned the `"lb"` case red.
- **T1 C9** · met · injected defect: UserSettingsPolicy.cs:52 holds the file's only `Ordinal`. Switching it to `OrdinalIgnoreCase` failed exactly `KG`, `Kg` and `LB`, as the report names. The test asserts the exact message `weightUnit must be kg or lb.`.
- **T1 C10** · met · injected defect: A non-blank-is-valid injection failed the 256-character case, and the 255-character Fact asserts a valid result.
- **T1 C12** · met · injected defect: Storing `WeightUnits.Default` in `Create` failed the `lb` case. The test asserts the subject, the unit, an empty `Id` and a null `UpdatedAt`.
- **T1 C13** · met · injected defect: Removing the unit check (UserSettingsMethods.cs:30) failed all 9 shared `InvalidWeightUnits` cases.
- **T1 C14** · met · injected defect: Removing the owner check (UserSettingsMethods.cs:29) failed all 4 `InvalidOwnerSubjects` cases: null, "", 3 spaces and 256 characters.
- **T1 C15** · met · injected defect: Removing the only `Touch()` call in `ChangeWeightUnit` left `UpdatedAt` null, so the test failed.
- **T1 C16** · met · injected defect: An unconditional first-statement `Touch()` turned `ChangeWeightUnit_WithTheCurrentUnit_LeavesTheUpdateTimeNull` red.
- **T1 C17** · met · injected defect: Assigning before the check failed all 9 cases on `WeightUnit` still being `lb`.
- **T1 C18** · met · injected defect: Deleting the WeightUnit rule failed all 9 cases. The test asserts a single failure with `PropertyName` `WeightUnit`, and `SatisfiesPolicy` runs on null too.
- **T1 C19** · met · injected defect: A `NotEqual("lb")` rule failed the `lb` case.
- **T1 C20** · met · injected defect: Deleting the OwnerSubject rule turned the empty-subject test red.
- **T1 C21** · met · injected defect: Changing the single `?? WeightUnits.Default` to `Pounds` turned `HandleAsync_WhenOwnerHasNoSettings_ReturnsKilograms` red.
- **T1 C22** · met · injected defect + reviewer-reproduced: The criterion's own Add+Save injection failed on the `Add` assertion. The reviewer separately injected only `await userSettingsRepository.SaveChangesAsync(cancellationToken);` before the return, and `HandleAsync_WhenOwnerHasNoSettings_WritesNothing` failed with "Expected to receive no calls matching"; reverted and confirmed byte-identical.
- **T1 C23** · met · injected defect: Returning `WeightUnits.Default` unconditionally turned `HandleAsync_WhenOwnerSavedPounds_ReturnsPounds` red.
- **T1 C24** · met · injected defect: Removing the single `Add` failed `Received(1).Add(subject && "lb")`. The test also asserts one `SaveChangesAsync` and the Add-then-Save order through its call log.
- **T1 C25** · met · injected defect + reviewer-reproduced: The criterion's unconditional create-and-Add failed on `settings.WeightUnit`. The reviewer separately injected `userSettingsRepository.Add(settings);` after `ChangeWeightUnit` in the else branch, and the test failed only on `DidNotReceive().Add`; reverted and confirmed byte-identical.
- **T1 C26** · met · injected defect: Returning the `Default` DTO failed both command-handler tests on `result.Value!.WeightUnit`.
- **T2 C3** · met · red step: `dotnet ef migrations has-pending-model-changes` with the worktree's absolute paths printed `No changes have been made to the model since the last migration.` with exit=0. The startRef half rests on the implementer's run before generating, which printed `Changes have been made to the model...` with exit=1.
- **T3 C5** · amended · met after amendment A1 (round 1: not met on its original letter, criterion question E1) · reviewer-reproduced (variant only): The test `AddUserSettingsMigrationTests.ReadColumns_AfterLatestMigration_HasExactlyTheFiveColumnsWithTheirTypeLengthNullabilityAndCollation` matches C-2's five columns. But the named injection does not make it fail: with only `maxLength: 3` the result was `Passed: 10` across the migration class. The premise is falsified at `20261223235130_AddUserSettings.cs:24`, where the explicit `type: "nvarchar(2)"` sets the column. With `type: "nvarchar(3)", maxLength: 3` at the same line, the test failed: "Expected field columns[4].Item3 to be 2, but found 3."
- **T3 C6, C7** · met · reviewer-reproduced: Under `unique: false`, `ReadIndexes_…` failed: "Expected field indexes[0].Item3 to be True, but found False." Same `unique: false` run: `Insert_SecondRowForTheSameOwnerSubject_…` failed with "Expected a <SqlException> to be thrown, but no exception was thrown."
- **T3 C8** · met · reviewer-reproduced: Under `[WeightUnit] IN (N'kg')`, `Insert_KilogramsAndPoundsForTwoOwnerSubjects_StoresBoth` failed with "The INSERT statement conflicted with the CHECK constraint "CK_UserSettings_WeightUnit"".
- **T3 C9** · met · reviewer-reproduced: Under `IN (N'kg', N'lb', N'st')`, the `(weightUnit: "st")` case failed with "no exception was thrown". The other three cases passed (`Failed: 1, Passed: 3`).
- **T3 C10** · met · reviewer-reproduced: With Down emptied, `MigrateToAsync_RemoveExerciseAttributesFromLatest_DropsTheUserSettingsTable` failed: "Did not expect a value, but found 1317579732."
- **T3 C11** · met · reviewer-reproduced: With the default changed to Pounds, `GetSettings_WithNoSettingsRecord_…` failed on `ReadWeightUnit(body)` ("they differ at index 0").
- **T3 C12** · met · reviewer-reproduced: With the GET adding a kg record and saving, the same test failed: "Expected (ReadOwnedAsync(user.Subject)) to be empty, but found at least one item."
- **T3 C13** · met · reviewer-reproduced: With the PUT always answering kg, `UpdateSettings_FirstSaveOfPounds_…` failed on `ReadWeightUnit(body)` ("they differ at index 0").
- **T3 C14** · met · reviewer-reproduced: With `Add` removed, the same test failed: "Expected rows to contain a single item, but the collection is empty."
- **T3 C15** · met · reviewer-reproduced: With an unconditional create-and-`Add`, `UpdateSettings_SecondSaveOfAnotherUnit_…` failed: "Expected response.StatusCode[0] to be … OK {value: 200}, but found … InternalServerError {value: 500}."
- **T3 C16** · met · reviewer-reproduced: With the GET always answering kg, `GetSettings_AfterSavingPounds_ReturnsPounds` failed on `ReadWeightUnit(body)`.
- **T3 C17** · met · reviewer-reproduced: Under `OrdinalIgnoreCase`, the `upper-kg`, `title-kg` and `upper-lb` cases of `…ForUserWithoutSettings_…` failed: "Expected … BadRequest {value: 400}, but found … InternalServerError {value: 500}" (`Failed: 3, Passed: 6`).
- **T3 C18, C19** · met · reviewer-reproduced: Under the SettingsEndpoints kg fallback, all 9 cases of `…AfterSavingPounds_…` failed on the 400 assertion (found OK 200). See advisory A1. Same run: all 9 cases of `…ForUserWithoutSettings_…` failed on the 400 assertion (`Failed: 18, Passed: 0` across both theories). See advisory A1.
- **T3 C20** · met · reviewer-reproduced: With the `OwnerSubject` filter removed from `FindWeightUnitAsync`, `SettingsIsolationTests.GetSettings_AfterAnotherUserSaves_…` failed on `secondAfterFirstSaved` ("they differ at index 0").
- **T3 C21** · met · reviewer-reproduced: With an `OwnerSubject` member on the request that the endpoint honours, `UpdateSettings_WithAnotherUsersSubjectAsOwnerSubjectInTheBody_…` failed on `named.GetWeightUnitAsync()` ("they differ at index 0").
- **T3 C22, C23** · met · reviewer-reproduced: With `.AllowAnonymous()` on the group, `GetSettings_WithoutSession_ReturnsUnauthorized` failed: expected 401, found 500. Same run: `UpdateSettings_WithoutSessionWithRequestedWith_…` failed: expected 401, found 500.
- **T3 C24** · met · reviewer-reproduced: With the `CsrfHeaderMiddleware` line deleted, `UpdateSettings_WithSessionWithoutRequestedWith_…` failed: expected 400, found OK 200. The title assertion matches the literal the criterion cites.
- **T3 C25** · met · reviewer-reproduced: Under `WithTags("Account")`, both cases of `…DescribesSettingsOperationWithItsIdTagSummaryAndExactResponses` failed: "to be equal to {"Settings"}, but {"Account"} differs at index 0."
- **T3 C26** · met · reviewer-reproduced: With the DTO member renamed to `Unit`, the `(get, 200)` and `(put, 200)` cases failed: "Expected propertyNames {"unit"} to contain "weightUnit"". The `(put, requestBody)` case passed, as expected (advisory A2).
- **T4 C4** · met · injected defect: weight.test.ts lines 8-14 assert 100 and 44.09245243697551 with `toBeCloseTo(…, 9)`. Report D1 injected the criterion's `kilograms * 2.2` at weight.ts:19 (a single occurrence), and both named tests failed.
- **T4 C5** · met · injected defect: weight.test.ts lines 22-24 assert 45.359237 with `toBeCloseTo(…, 9)`. Report D2 injected the criterion's division at weight.ts:24, and the named test failed.
- **T4 C6** · met · injected defect: weight.test.ts lines 16-18 and 26-28 use `toBe` for 0, 2.5 and 102.5 on both functions. Report D3 applied the criterion's every-unit pound conversion in `fromKilograms` at weight.ts:19, and the 2.5 and 102.5 cases failed.
- **T4 C7** · met · injected defect: weight.test.ts lines 31-38 build 14 cases (WEIGHT_UNITS × the 7 listed values) and assert `toBeCloseTo(v, 9)`. Report D4 injected `Math.round` at weight.ts:19, and the 2.5-through-lb round trip failed.
- **T4 C8** · met · injected defect: weight.test.ts lines 42-54 assert all 9 strings exactly as the criterion lists them, and the verbose run shows each passing, -0 included. Report D5 injected the criterion's `Math.round(value * 100) / 100` at weight.ts:34, and the 1.005 case failed with `'1 kg'`.
- **T4 C9** · met · injected defect: weight.test.ts lines 56-58 assert `toThrow(RangeError)` for NaN, Infinity and -Infinity. Report D6 removed the finiteness check at weight.ts:31-33, and all 3 cases failed with "didn't throw".
- **T5 C1** · met · injected defect (D1–D3 sit in this file): `settingsApi.ts:7-12` exports `get(): Promise<UserSettings>` and `update(input: UserSettingsInput): Promise<UserSettings>`, takes its types from `../types/settings`, and calls only `apiClient` (its only imports are the types and `./client`).
- **T5 C3** · met · injected defect (D1, a single site: the `settingsPath` constant): `settingsApi.test.ts:30-40` checks one call to `http://localhost:5080/api/settings` with method GET and the resolved body. The injected path `/api/setting` turned it red.
- **T5 C4** · met · injected defect (D2): `settingsApi.test.ts:44-56` checks PUT, both headers, the body via `toStrictEqual({ weightUnit: 'lb' })` and the resolved body. Swapping in `apiClient.post` gave `expected 'POST' to be 'PUT'`.
- **T5 C5** · met · injected defect (D3): `settingsApi.test.ts:58-73` checks `instanceof ApiError`, status 400 and `problem.errors`. The injected catch that resolves kg turned it red.
- **T5 C6** · met · injected defect (D4, line 53): `AccountPage.test.tsx:152-162` checks the group holds exactly 2 radios, Kilograms then Pounds, with Kilograms checked. A hard-coded `'lb'` turned it red.
- **T5 C7** · met · injected defect (D5): `AccountPage.test.tsx:164-169`. A hard-coded `'kg'` turned it red.
- **T5 C8** · met · injected defect (D6): `AccountPage.test.tsx:171-180` asserts `update.mock.calls` `toStrictEqual([[{ weightUnit: 'lb' }]])`. An injected save of kg turned it red.
- **T5 C9** · met · injected defect (D7): `AccountPage.test.tsx:182-193` keeps the GET answering kg. Replacing `setQueryData` with `invalidateQueries(['settings'])` failed only this test.
- **T5 C10** · met · injected defect (D8): `AccountPage.test.tsx:195-204` asserts `getByRole('status')` has the text `/^Weight unit saved\.$/`. Removing the status element turned it red.
- **T5 C11** · met · injected defect (D9): `AccountPage.test.tsx:206-216` uses `new ApiError(500, null)` and the exact alert text. Removing the alert turned it red.
- **T5 C12** · met · reviewer-reproduced, plus injected defect (D10): `AccountPage.test.tsx:218-228`. The implementer's D10 used mutation state, not the component state the criterion names, so the reviewer injected a `useState` chosen unit (set on change, never cleared) into `AccountPage.tsx`. The test failed with `Received element is not checked:`, and so did `removes the failure alert…` (2 failed, 12 passed). Reverted; `cmp` matched both the reviewer's copy and the implementer's pristine copy (rc=0).
- **T5 C13** · met · injected defect (D11): `AccountPage.test.tsx:245-255` uses a deferred promise that is never settled. Injecting the query's data as the in-flight value failed only this test.
- **T5 C14** · met · injected defect (D12): `AccountPage.test.tsx:257-267` asserts `toHaveBeenCalledTimes(1)`. Removing `if (save.isPending) return` (`AccountPage.tsx:27`) gave 2 calls.
- **T5 C15** · met · injected defect (D13): `AccountPage.test.tsx:269-278` checks the exact `Loading settings...` status and no radio. Rendering the group while pending failed it.
- **T5 C16** · met · injected defect (D14): `AccountPage.test.tsx:280-291` checks the exact load-failure alert and no radio. Rendering the group on error failed it.
- **T5 C21** · met · injected defect (D15): The grep printed line 3 (the import) and line 24 (`WEIGHT_UNITS.map`). Injecting `.slice(0, 1)` made the two-radios test fail with "length of 2 but got 1".
- **T5 C22** · met · injected defect (D16): `AppHeader.test.tsx:120-133` checks exactly 2 links, Exercises `/exercises` then Account `/account`, inside banner > nav "Main". Removing the Account link failed only this test.
- **T5 C23** · met · injected defect (D17): `AppHeader.test.tsx:135-141` signs out and asserts there is no Account link. Rendering the link outside the signed-in branch failed only this test.
- **T6 C6** · met · reviewer-reproduced: Test settings.spec.ts:85 went red at :91 (`toBeChecked` on Kilograms) under `value="lb"` at AccountPage.tsx:53.
- **T6 C7** · met · reviewer-reproduced: Under `apiClient.put<UserSettings>(settingsPath, { unit: input.weightUnit })` at settingsApi.ts:12, test :85 went red at :99. The stub answers the invalid body with a 400, so the status never reads "Weight unit saved.". The exact-body `toEqual` at :100 is only reached by a body the stub accepts; by reading, it compares the body, so an extra or renamed key fails it. The header is also asserted there.
- **T6 C8** · met · reviewer-reproduced: Under `value={save.isPending || save.isSuccess ? save.variables.weightUnit : 'kg'}` at AccountPage.tsx:53, test :85 went red at :104 (Pounds `toBeChecked` after the reload). The stub's GET answers the `saved` closure that the PUT sets (spec:46, :53, :59).
- **T6 C9** · met · reviewer-reproduced: Under `<fieldset className="min-w-0" onKeyDown={(event) => event.preventDefault()}>` at WeightUnitFieldset.tsx:21, test :109 went red at :117 (Pounds `toBeChecked`).
- **T6 C10** · met · reviewer-reproduced: Under `size-6` replaced by `size-4` at WeightUnitFieldset.tsx:32, test :122 went red at :129: "Kilograms (kg) is at least 24 px wide", expected >= 24, received 16.
- **T6 C11** · met · reviewer-reproduced: Under `<fieldset className="min-w-0 min-w-96">` at WeightUnitFieldset.tsx:21, test :141 went red at :146: scrollWidth - clientWidth expected <= 0, received 56.
- **T6 C12** · met · reviewer-reproduced: Under `<Link to="/exercises" ...>` at AppHeader.tsx:42, test :152 went red at :162 (`toHaveURL`, received `http://localhost:5173/exercises`).

**Coverage**, as mapped at Gate 2, amended where an amendment changed a contract, and checked at Gate 3 (`coverage.md`). A `called` row means something calls the operation, not that a user can reach it.

- 14 of 15 definition-of-done items are met by their covering tasks' verdicts. All 8 contract rows are `called` or `applied`, and all three predictions (`getSettings`, `updateSettings` and C-2) are confirmed. No contract changed by amendment: A1 amended `manifest.json` only.
- **Item 15**, the human check: uncovered at Gate 2 and routed to a human check at Gate 3 (D2). End state: decided by human check H1, below.

**Limits:** none — every verification command ran in the worktree. `npm run test:e2e` was the one command not runnable at Gate 2, because DM Auth's dev server held port 5173. Re-probed at the session tip `24c55b0` with the port free, it gave `62 passed (13.2s)`, exit 0.

**Human checks:** one, as Gate 1 listed.

**H1.** The Weight unit survives a reload, against a local DM Auth (spec item 15).

This check writes to your real local data. Gate 3 has already applied the `AddUserSettings` migration to the local `DMFitness` database on `localhost\Dev`, using the README's `dotnet ef database update` from the worktree. Its Down drops the table. Choosing a unit in step 3 writes your user's row to `dbo.UserSettings`.

The orchestrator started all four servers and stops them after you answer, before the approval:

- DM Fitness API: `dotnet run --project C:/Users/dmarq/Development/Repos/dm-fitness/.claude-worktrees/20261223-2241-user-settings-units/src/DMFitness.Web` (5080, `/health/ready` 200).
- DM Fitness client: `npm --prefix C:/Users/dmarq/Development/Repos/dm-fitness/.claude-worktrees/20261223-2241-user-settings-units/src/DMFitness.Client run dev` (5173, 200).
- DM Auth API and client: from a scratch copy of DM Auth `main` at `a422776`, on 7259 (discovery document 200) and on 5174 (200).

The worktree is removed when this pull request merges. After the merge, the same check runs from the main checkout with `dotnet run --project src/DMFitness.Web`, and `npm run dev` in `src/DMFitness.Client`.

1. Open `http://localhost:5173` and select **Sign in** once. Sign in at DM Auth, and DM Fitness opens again, signed in.
2. In the header, select **Account**. The Account page shows the **Weight unit** group with **Kilograms (kg)** selected.
3. Choose **Pounds (lb)**. **Weight unit saved.** appears. Reload the page, and **Pounds (lb)** is still selected.
4. Choose **Kilograms (kg)** and reload the page. **Kilograms (kg)** is selected.

Pass: every step reads as written. Fail: anything else, for example **Kilograms (kg)** after the reload in step 3, the error **Could not save your weight unit. Try again later.**, or no **Account** link.

**Open human checks from earlier sessions.** Each stays in `.sir/backlog.md` until someone makes it. Neither can be made on this machine:

- From `20261222-2119-dm-auth-endpoints-adoption`: on the production VM, check that a client origin ending in `/` stops the API, as `docs/deployment.md` §11.4 says. This needs the production VM in a maintenance window.
- From `20261222-2319-custom-exercises`: on a physical phone or tablet, check that the delete confirmation keeps focus after a tap. This needs the deployed site and a device.

## 3. What ran

- **T1** · sir-backend-engineer, then sir-reviewer · backend · opus / opus · 1 review · 0 rounds · 0 redispatches · 8069967
- **T2** · sir-database-engineer, then sir-reviewer · database · opus / opus · 1 review · 0 rounds · 0 redispatches · 8449d22
- **T3** · sir-test-engineer, then sir-reviewer · test · opus / opus · 1 review · 0 rounds · 0 redispatches · 24c55b0
- **T4** · sir-frontend-engineer, then sir-reviewer · frontend · opus / opus · 1 review · 0 rounds · 0 redispatches · d13d8cf
- **T5** · sir-frontend-engineer, then sir-reviewer · frontend · opus / opus · 1 review · 0 rounds · 0 redispatches · 3685037
- **T6** · sir-test-engineer, then sir-reviewer · test · opus / opus · 1 review · 0 rounds · 0 redispatches · 8e6144d
- **T7** · sir-architect, then sir-reviewer · architecture · opus / opus · 1 review · 0 rounds · 0 redispatches · a838639

Other dispatches: sir-architect for the decomposition (opus), and sir-git on haiku for `init-session` and the seven task commits.

**Amendments:** 1.

- **A1** · `manifest.json` · authorized by E1: T3 C5's demonstration changed from changing `maxLength: 2` to `maxLength: 3` for `WeightUnit` to changing `type: "nvarchar(2)", maxLength: 2` to `type: "nvarchar(3)", maxLength: 3` at line 24 of `*_AddUserSettings.cs`.

**Change surface:** `b64afc0..24c55b0` (`git merge-base main feat/user-settings-units` to the branch tip). 7 commits, 51 files changed, 3653 insertions, 13 deletions. `git diff b64afc0..24c55b0` shows the full diff. This session runs in PR mode, so GitHub performs the merge after this gate and there is no local merged tree to compare.

## 4. Advisory findings

Contract gaps: 1

- `src/DMFitness.Client/src/pages/AccountPage.tsx:53` (T6 A1): TanStack Query v5 sends its notifications through `setTimeout(0)`, so `save.isPending` renders one task after the click. In that gap the controlled radio briefly shows `kg` again, against `C-4-client-ui.md:45` ("the chosen radio is shown checked while the save is in flight"). By reading only, not demonstrated: a second choice of Pounds within that task gets past the `save.isPending` guard at `:27` and could send a second PUT, against C-4:46 ("choosing again sends no request").

Session conduct: 2

- T5 C12 (`AccountPage.tsx:53`, D10): the implementer's demonstration injected mutation state, not the component state the criterion names. The reviewer closed the gap with its own `useState` reproduction, and the test does discriminate.
- T7 C5, in `manifest.json`: in Git Bash `sed` drops CR when it reads a file, so the criterion's `sed '52d' docs/roadmap.md | sha256sum` gives the same hash, `a466e19c…`, for the LF base blob and the CRLF working-tree file. The hash cannot see line endings; only `file` and the CR count measured them.

Test and CI concerns: 5, in `reviews/T1.md`, `T3.md`, `T4.md` and `T5.md`.

Cosmetics: 3, in `reviews/T1.md` and `T4.md`.

## 5. Metrics

- **userInteractions:** 4. That is Gate 1, Gate 2, the E1 escalation and this gate, with the closeout question inside it.
- **escalationsRaised:** 1 (E1, `external-contract`, resolved by amendment A1).
- **reviewRounds:** 0. This is the sum of the `Rounds` column in section 3.
