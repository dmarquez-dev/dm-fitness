# Coverage

<!-- Definition of done: one row per spec.md item. `Item`, `Covering task`, and
     `Gate 2` are written at Gate 2; `End state` is written at Gate 3. -->

| Item | Covering task | Gate 2 | End state |
|---|---|---|---|
| 1. Settings entity keyed by subject; unit `kg` or `lb`; invalid subject or unit cannot be stored | T1 | covered | met: T1 35/35 met |
| 2. `AddUserSettings` creates the table, unique subject, unit constraint; released migrations byte-identical; no pending model changes | T1, T2 | covered | met: T1 35/35 met, T2 10/10 met |
| 3. Migration test: table, columns, unique index, constraint; Down removes the table | T3 | covered | met: T3 30/30 met (C5 under amendment A1) |
| 4. GET with no record answers `kg` and writes no row | T3, T1 | covered | met: T3 30/30 met, T1 35/35 met |
| 5. PUT `lb` answers `lb`, creates on first save, updates the same record later; GET then answers `lb` | T3, T1 | covered | met: T3 30/30 met, T1 35/35 met |
| 6. PUT with a bad unit answers 400 keyed only `weightUnit` and changes nothing | T3, T1 | covered | met: T3 30/30 met, T1 35/35 met |
| 7. Settings are per user | T3 | covered | met: T3 30/30 met |
| 8. 401 signed out; PUT 400 without `X-Requested-With` | T3 | covered | met: T3 30/30 met |
| 9. OpenAPI documents both operations under `Settings` with `weightUnit` | T3 | covered | met: T3 30/30 met |
| 10. Account page Weight unit section: saved unit selected, change saves, failed save keeps the saved unit; header **Account** link (D3) | T5, T6 | covered | met: T5 29/29 met, T6 15/15 met |
| 11. Conversion and display helper, 1 lb = 0.45359237 kg, with Vitest | T4 | covered | met: T4 14/14 met |
| 12. Playwright spec: change to `lb`, PUT body, `lb` after reload | T6 | covered | met: T6 15/15 met |
| 13. dotnet build and test; npm build, lint, test and test:e2e | T3, T6 (T1, T2, T4, T5 partial) | covered | met: T3 30/30 met, T6 15/15 met |
| 14. README migration lists and manual check; roadmap status line | T7 | covered | met: T7 6/6 met |
| 15. Human check: Weight unit on the Account page survives a reload, against a local DM Auth | human check at Gate 3 | uncovered: D2, human check at Gate 3; the orchestrator migrates the local `DMFitness` database to `AddUserSettings`, checks DM Fitness's row in DMAuth's `Clients` table and starts both APIs and both clients, then the user signs in once and opens the page with the header's **Account** link | met: human check H1 passed at Gate 3, made against the worktree at `24c55b0` (DM Fitness API and client from the worktree, DM Auth API and client from a scratch copy of DM Auth `main` at `a422776`, local `DMFitness` migrated to `AddUserSettings`) |

<!-- Contract operations: one row per declared contract operation. `Operation`,
     `Consuming task`, and `Gate 2` are written at Gate 2; `Implementing task`
     and `End state` are written at Gate 3. -->

| Operation | Implementing task | Consuming task | Gate 2 | End state |
|---|---|---|---|---|
| C-1 `getSettings` (`GET /api/settings`) | T1 | T5 (`settingsApi.get`), T3 (tests), T6 (through T5, against a stub) | covered; predicted `called` | called: `src/DMFitness.Client/src/api/settingsQueries.ts` (`settingsApi.get()`, which requests the path; the operation id itself is found only at `.WithName` and in SettingsOpenApiTests); prediction confirmed |
| C-1 `updateSettings` (`PUT /api/settings`) | T1 | T5 (`settingsApi.update`), T3 (tests), T6 (through T5, against a stub) | covered; predicted `called` | called: `src/DMFitness.Client/src/pages/AccountPage.tsx` (`settingsApi.update(input)`, which requests the path); prediction confirmed |
| C-2 `dbo.UserSettings` and the migration `AddUserSettings` | T2 (T1 the mapping) | T1 (`UserSettingsRepository` at runtime), T3 (schema and migration tests), T7 (names it) | covered; predicted `applied` | applied: `FitnessDbContext.UserSettings`, read and written by `UserSettingsRepository.cs`; the migration was applied to the local `DMFitness` database at Gate 3 with the README's `dotnet ef database update`; prediction confirmed |
| C-3 `WEIGHT_UNITS` | T4 | T5 (renders the radios from it) | covered | called: `src/DMFitness.Client/src/components/WeightUnitFieldset.tsx` |
| C-3 `WeightUnit` | T4 | T4 (helper signatures), T5, T6 | covered | called: `src/DMFitness.Client/src/components/WeightUnitFieldset.tsx`, `src/DMFitness.Client/src/pages/AccountPage.tsx` |
| C-3 `UserSettings` | T4 | T5 (`settingsApi`) | covered | called: `src/DMFitness.Client/src/api/settingsApi.ts` |
| C-3 `UserSettingsInput` | T4 | T5 (`settingsApi.update`) | covered | called: `src/DMFitness.Client/src/api/settingsApi.ts`, `src/DMFitness.Client/src/pages/AccountPage.tsx` |
| C-4 Account page Weight unit section and header **Account** link | T5 | T6 (locators, the header link), T7 (README manual check) | covered | applied: `AccountPage.tsx` renders `WeightUnitFieldset`; `AppHeader.tsx` links **Account** to `/account` |
