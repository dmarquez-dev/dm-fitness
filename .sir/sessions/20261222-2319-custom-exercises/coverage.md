# Coverage

| Item | Covering task | Gate 2 | End state |
|---|---|---|---|
| 1. Nullable owner on `Exercise` | T1, T2 | covered | met: T1 17/17, T2 17/17 |
| 2. One migration: owner column, nullable unique `SourceId`, list index, Up and Down | T2 | covered | met: T2 17/17 |
| 3. Seeder still inserts 876 ownerless rows, rerun changes nothing | T2 | covered | met: T2 17/17 |
| 4. `CreateCustom` and `Update` domain methods | T1 (T3 handlers, T4 API) | covered | met: T1 17/17, T3 17/17, T4 23/23 |
| 5. A catalog exercise cannot be edited | T1 | covered | met: T1 17/17 |
| 6. Field rules raise `DomainException` naming the field | T1 (T3 validators, T4 API) | covered | met: T1 17/17, T3 17/17, T4 23/23 |
| 7. Vocabularies declared once on each side, matching the seed | T1, T2, T5 | covered | met: T1 17/17, T2 17/17, T5 12/12 |
| 8. Name stored trimmed | T1 | covered | met: T1 17/17 |
| 9. `POST` creates, 201 with `Location` | T3, T4 | covered | met: T3 17/17, T4 23/23 |
| 10. `PUT` replaces, 200 | T3, T4 | covered | met: T3 17/17, T4 23/23 |
| 11. `DELETE` deletes, 204, then `GET` 404 | T3, T4 | covered | met: T3 17/17, T4 23/23 |
| 12. `PUT` and `DELETE` of catalog, another user's, unknown or malformed id answer 404 | T3, T4 | covered | met: T3 17/17, T4 23/23 |
| 13. `GET` of another user's exercise answers 404 | T3, T4 | covered | met: T3 17/17, T4 23/23 |
| 14. Invalid body answers 400 naming every failing field | T3, T4 | covered | met: T3 17/17, T4 23/23 |
| 15. Owner's duplicate name answers 409; other names accepted | T3, T4 | covered | met: T3 17/17, T4 23/23 |
| 16. List returns catalog plus own; `source` filter; invalid `source` 400 | T3, T4 | covered | met: T3 17/17, T4 23/23 |
| 17. `isCustom` on list items and detail | T3, T4 | covered | met: T3 17/17, T4 23/23 |
| 18. New operations in `/openapi/v1.json` | T3, T4 | covered | met: T3 17/17, T4 23/23 |
| 19. Sign-in and `X-Requested-With` required | T4 | covered | met: T4 23/23 |
| 20. Case-insensitive name search in one place, non-ASCII test | T3, T4 | covered | met: T3 17/17, T4 23/23 |
| 21. `DomainException` 400 and other exception 500 integration test | T4 | covered | met: T4 23/23 |
| 22. "Custom" label in the list and on the detail | T6 | covered | met: T6 22/22 |
| 23. Source filter in the URL and sent to the API | T5, T6, T7 | covered | met: T5 12/12, T6 22/22, T7 17/17 |
| 24. Create and edit forms | T6, T7 | covered | met: T6 22/22, T7 17/17 |
| 25. Field errors, 409 on Name, typed values kept | T5, T6, T7 | covered | met: T5 12/12, T6 22/22, T7 17/17 |
| 26. Delete with confirmation; no actions on catalog exercises | T6, T7 | covered | met: T6 22/22, T7 17/17 |
| 27. WCAG 2.2 AA: labels, errors, focus, 24-pixel targets | T6, T7 | covered | met: T6 22/22, T7 17/17 |
| 28. No horizontal scrolling at 360 pixels | T6, T7 | covered | met: T6 22/22, T7 17/17 |
| 29. Vitest and Playwright coverage | T5, T6, T7 | covered | met: T5 12/12, T6 22/22, T7 17/17 |
| 30. `dotnet build` 0 warnings, `dotnet test` 0 failed | T4 (T2, T3 interim) | covered | met: T4 23/23 |
| 31. `npm run build`, `lint`, `test`, `test:e2e` pass | T7 (T5, T6 interim) | covered | met: T7 17/17 |
| 32. Roadmap milestone 3 status names features 1, 2 and 10 done | T8 | covered | met: T8 6/6 |
| 33. No changed file gains a session citation, except roadmap status lines | T1 to T8 | covered | met: T1 17/17, T2 17/17, T3 17/17, T4 23/23, T5 12/12, T6 22/22, T7 17/17, T8 6/6 |
| 34. Gate 3 removes three backlog rows | orchestrator | uncovered; Gate 2 D3: the orchestrator fills it at Gate 3 from the records commit's diff of `.sir/backlog.md`, recorded here | met: `git diff --stat -- .sir/backlog.md` in the main checkout printed 6 insertions and 3 deletions. The three deleted lines are the `DomainException` integration test row (`20261120-0335-foundation`), the custom exercises row (`20261123-0700-product-vision`) and the case-insensitive search row (`20261202-2126-exercise-catalog`) |
| 35. H1 human check | orchestrator | uncovered; Gate 2 D3: the orchestrator fills it at Gate 3 from the user's H1 observation, recorded in `report.md` | met: human check H1 passed at Gate 3 at 360 pixels with a second DM Auth user. It ran against DM Fitness's API and client from the session worktree, and DM Auth's API and client from a scratch copy of DM Auth `main` at `5a667b7`, with its packages installed |
| 36. README opening paragraph names custom exercises | T8 | covered | met: T8 6/6 |
| 37. README catalog check lists `AddCustomExercises` | T8 | covered | met: T8 6/6 |
| 38. README custom exercises manual check | T8 | covered | met: T8 6/6 |
| 39. Roadmap milestone 2 status line no longer says feature 3 stays open | T8 | covered | met: T8 6/6 |

| Operation | Implementing task | Consuming task | Gate 2 | End state |
|---|---|---|---|---|
| `listExercises` (`http-api.yaml`) | T3 | T5 (`exerciseApi.list`), T4 | covered | called (pre-existing): `src/DMFitness.Client/src/api/exerciseApi.ts:26` |
| `getExercise` (`http-api.yaml`) | T3 | T5 (`exerciseApi.get`), T4 | covered | called (pre-existing): `src/DMFitness.Client/src/api/exerciseApi.ts:31` |
| `createExercise` (`http-api.yaml`) | T3 | T5 (`exerciseApi.create`), T4 | covered | called: `src/DMFitness.Client/src/api/exerciseApi.ts:38` |
| `updateExercise` (`http-api.yaml`) | T3 | T5 (`exerciseApi.update`), T4 | covered | called: `src/DMFitness.Client/src/api/exerciseApi.ts:41` |
| `deleteExercise` (`http-api.yaml`) | T3 | T5 (`exerciseApi.remove`), T4 | covered | called: `src/DMFitness.Client/src/api/exerciseApi.ts:43` |
| `PolicyResult` (`server.md` §1) | T1 | T3 (validators) | covered | called: `src/DMFitness.Application/Features/Exercises/Commands/PolicyRuleBuilderExtensions.cs:31` |
| `ExerciseVocabulary` (`server.md` §1) | T1 | T2 (vocabulary and seed test) | covered | called: `src/DMFitness.Domain/Policies/ExercisePolicy.cs:85` (second search; absent at base) |
| `ExercisePolicy.Validate*` (`server.md` §1) | T1 | T3 (validators) | covered | called: `src/DMFitness.Application/Features/Exercises/Commands/CreateExercise/CreateExerciseCommandValidator.cs:23` |
| `ExercisePolicy` length constants (`server.md` §1) | T1 | T2 (`ExerciseConfiguration`) | covered | called: `src/DMFitness.Infrastructure/Persistence/Configurations/ExerciseConfiguration.cs:50` and `:56` |
| `Exercise.CreateCustom` (`server.md` §1) | T1 | T3 (create handler) | covered | called: `src/DMFitness.Application/Features/Exercises/Commands/CreateExercise/CreateExerciseCommandHandler.cs:47` |
| `Exercise.Update` (`server.md` §1) | T1 | T3 (update handler) | covered | called: `src/DMFitness.Application/Features/Exercises/Commands/UpdateExercise/UpdateExerciseCommandHandler.cs:57` |
| `ExerciseSummaryDto`, `ExerciseDto` (`server.md` §2) | T3 | T4 (strict deserialization) | covered | called (pre-existing): `src/DMFitness.Infrastructure/Persistence/Repositories/ExerciseReadRepository.cs:57` and `:103` |
| `ExerciseSeedFile.Records` (`server.md` §4) | T2 | T4 | covered | called (test seam): `tests/DMFitness.Tests.Integration/Exercises/ExerciseCatalogApiTests.cs:92`, present at base; T4's new test files do not call it |
| `ExerciseTable.ReadAllAsync` (`server.md` §4) | T2 | T4 | covered | called (test seam): `tests/DMFitness.Tests.Integration/Exercises/ExerciseCatalogApiTests.cs:56`, present at base; T4's new test files do not call it |
| Vocabulary constants and limits (`client.ts`) | T5 | T6 (form schema, filter) | covered | called: `src/DMFitness.Client/src/components/ExerciseForm.tsx:52`, `src/DMFitness.Client/src/pages/ExercisesPage.tsx:123` |
| `exerciseApi.list`, `get`, `create`, `update`, `remove` (`client.ts`) | T5 | T6 | covered | called: `create` at `src/DMFitness.Client/src/pages/ExerciseCreatePage.tsx:15`, `update` at `src/DMFitness.Client/src/pages/ExerciseEditPage.tsx:22`, `remove` at `src/DMFitness.Client/src/pages/ExerciseDetailPage.tsx:21`; `list` and `get` called (pre-existing) at `src/DMFitness.Client/src/api/exerciseQueries.ts:19` and `:27` |
| `ApiError` (`client.ts`) | T5 | T6 (error display) | covered | called: `src/DMFitness.Client/src/components/ExerciseForm.tsx:109` |
| `exercisesQueryKey` (`client.ts`) | T5 | T6 (invalidation) | covered | called: `src/DMFitness.Client/src/pages/ExerciseCreatePage.tsx:17` |
