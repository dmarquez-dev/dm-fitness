sir-sdlc 1.0.62 — Gate 3 report — 20261202-2126-exercise-catalog

**Decisions needed:** none blocking — all four escalations resolved with no deferred action; Gate 3 asks a disposition on 6 findings in section 4.

## 2. Acceptance criteria

154 criteria, 154 met, from `node validate.mjs criteria manifest.json` and the per-criterion verdicts in `reviews/<task-id>.md`.

- **T1** · backend · 20 criteria · 20 met
- **T2** · database · 18 criteria · 18 met
- **T3** · backend · 17 criteria · 17 met
- **T4** · test · 27 criteria · 27 met
- **T5** · frontend · 17 criteria · 17 met
- **T6** · frontend · 26 criteria · 26 met
- **T7** · test · 19 criteria · 19 met
- **T8** · architecture · 10 criteria · 10 met

Amended:

- **T1 C18** · met · amended (A1): unit suite 0 failed and at least 32 plus T1's tests passed; every integration failure is the unresolved `IExerciseReadRepository`. Evidence: unit `Failed: 0, Passed: 72`; all 39 integration failures carry `Unable to resolve service for type 'DMFitness.Application.Common.Interfaces.IExerciseReadRepository'`. T2 C17 then ran the whole suite green.

Demonstrations: 85 criteria rest on the 16 rows below.

- **T1 C4–C14, C19** · injected defect; reviewer-reproduced: I1–I13 at `Exercise.cs` and the two handlers, each cited test seen red, reverted and read back; R1 (`return null;` -> `return string.Empty;`) and R2 (`.ContinueWith(t => t.Result with { })`) closed the disclosed gaps for the null rows of C7–C11 and the BeSameAs half of C12
- **T2 C6** · reviewer-reproduced: pinned upstream downloaded, `sha256sum` 5bb747e3…40bf, the criterion's `python -I -c ...` printed `876 True 0`
- **T2 C10, C11** · reviewer-reproduced: `dotnet ef database update` on DMFitness_T2Review applied `20261203003725_AddExerciseCatalog`, count `876 -995532266`; second run "No migrations were applied", same count
- **T2 C14** · injected defect: registration commented out -> integration 39 of 48 failed; reverted, cmp 0
- **T3 C4–C13, C16** · injected defect: I1–I10 at named unique lines of `ExerciseEndpoints.cs`, one live at a time, `cmp`-confirmed and read back; every one of the 10 tests red under at least one
- **T4 C3** · red step: unreachable `DMFITNESS_TEST_SQLSERVER` gave `Failed: 20, Passed: 58`, the 20 being exactly the SQL Server cases
- **T4 C5–C9** · reviewer-reproduced: seeder defects (one record dropped, existence check dropped, early return, `UseSeeding` removed, instructions reversed) each turned its test red
- **T4 C11–C14** · reviewer-reproduced: OrderBy `SourceId`, a case-sensitive collation, `EF.Functions.Like`, and `|| exercise.SecondaryMuscles.Contains(muscle)` each turned its test red
- **T5 C4–C13, C16** · red step; injected defect: red run 12 of 12 failed against stubs, plus 13 injected defects, one live at a time, each reverted with `cmp` and read back
- **T6 C2** · red step: `Unable to find role="navigation" and name "Main"`
- **T6 C3, C5–C21, C25** · injected defect; reviewer-reproduced: named-line injections in the page and component files; injection 16 re-run alone by the reviewer (`Found a label with the text of: Muscle ... no form control was found`), restored, `cmp` IDENTICAL
- **T7 C2–C7, C9, C11, C13–C16** · injected defect: the implementer's in-browser injections (served-module rewrite, exactly-once replacement enforced, scoped `--grep`)
- **T7 C8** · reviewer-reproduced: `<RequireAuth>` removed from `GuardedExercisesPage` -> `page.waitForRequest: Test timeout of 30000ms exceeded.`
- **T7 C10** · reviewer-reproduced: `whitespace-nowrap` on the name Link -> `Expected: <= 0  Received: 128`
- **T7 C12** · reviewer-reproduced: `<label>` dropped for `Muscle` -> `a combobox has an empty accessible name … Received string: ""`
- **T8 C4, C5** · reviewer-reproduced: the README's `dotnet ef database update` on DMFitness_T8Review applied the migration and seeded 876; a second run applied nothing, count stayed 876

Every row: `reviews/T1.md` to `reviews/T8.md`.

**Coverage**, as mapped at Gate 2, amended where an amendment changed a contract, and checked at Gate 3: all 13 definition-of-done rows met (DoD7's CI half is read from the pull request's checks at closeout, since `closeout.mjs publish` opens the pull request only after approval); all 17 contract-operation rows `called` or `applied`, every prediction confirmed. No row was uncovered at Gate 2, and none is `not met` or `not called`. A `called` row means something calls the operation, not that a user can reach it.

**Limits:** none — every verification command ran in the worktree. Re-probed at `d967d5f`: `dotnet build` 0 Warning(s) 0 Error(s); `dotnet test` unit 72 and integration 78 passed, 0 failed; `npm run build` and `npm run lint` exit 0; `npm test` 73 passed; `npm run test:e2e` 29 passed.

**Human checks.** Gate 1 listed one; one is added, because Docker is absent on this machine, so only CI can show the SQL Server container path (T4's human observation).

H1, the catalog on a phone (Gate 1's check, T8's observation). It touches real data: step 1 applies the `AddExerciseCatalog` migration to your local `DMFitness` database on `localhost\Dev` and inserts 876 rows, which no Gate 3 approval can undo. It also needs DM Auth running for sign-in (with DM Auth's client on 5174, per the lesson in `.sir/lessons.md`).

1. Migrate and seed: `dotnet ef database update --project C:/Users/dmarq/Development/Repos/dm-fitness/.claude-worktrees/20261202-2126-exercise-catalog/src/DMFitness.Infrastructure --startup-project C:/Users/dmarq/Development/Repos/dm-fitness/.claude-worktrees/20261202-2126-exercise-catalog/src/DMFitness.Infrastructure --connection "Server=localhost\Dev;Database=DMFitness;Trusted_Connection=True;TrustServerCertificate=True"`.
2. Run the API: `dotnet run --project C:/Users/dmarq/Development/Repos/dm-fitness/.claude-worktrees/20261202-2126-exercise-catalog/src/DMFitness.Web`.
3. Run the client: `npm --prefix C:/Users/dmarq/Development/Repos/dm-fitness/.claude-worktrees/20261202-2126-exercise-catalog/src/DMFitness.Client run dev`.
4. In the browser's developer tools, switch to a 390 px wide viewport, open `http://localhost:5173` and sign in.
5. Select **Exercises** in the header. Pass: the list shows 20 exercises under `876 exercises`, with no horizontal scrollbar.
6. Type `curl` in **Search exercises** and select **Search**, then pick a value in **Muscle**, **Equipment**, **Level** or **Category**. Pass: the list and the count narrow each time.
7. Select an exercise. Pass: its detail page shows **Primary muscles** and its **Instructions**. Fail on any step: say which and what you saw.

Stop the API and the client before you answer the approval: the worktree is removed when the pull request merges, and a running server holds it. After the merge the same check runs from the main checkout with the README's own commands under "Checking it by hand".

H2, CI on SQL Server (T4's observation). It cannot be made at this gate: `closeout.mjs publish` opens the pull request only after approval. The result is taken from `closeout.mjs wait`'s `checks` outcome and reported as `CI at the merge: <checks>.` in the exit summary; to see it yourself, open the `api` job of the pull request's run and confirm "Wait for SQL Server" succeeds and Test reports the integration tests passing with 0 skipped.

No human check is open in `.sir/backlog.md`.

## 3. What ran

- **T1** · sir-backend-engineer, then sir-reviewer · backend · opus / opus · 1 review · 0 rounds · 0 redispatches · 4e18509
- **T2** · sir-database-engineer, then sir-reviewer · database · opus / opus · 1 review · 0 rounds · 0 redispatches · 1059d86
- **T3** · sir-backend-engineer, then sir-reviewer · backend · opus / opus · 1 review · 0 rounds · 0 redispatches · 826e065
- **T4** · sir-test-engineer, then sir-reviewer · test · opus / opus · 1 review · 0 rounds · 0 redispatches · 1e5316f
- **T5** · sir-frontend-engineer, then sir-reviewer · frontend · opus / opus · 1 review · 0 rounds · 0 redispatches · 039a553
- **T6** · sir-frontend-engineer, then sir-reviewer · frontend · opus / opus · 1 review · 0 rounds · 0 redispatches · bdf0d52
- **T7** · sir-test-engineer, then sir-reviewer · test · opus / opus · 1 review · 0 rounds · 0 redispatches · 31ebae3
- **T8** · sir-architect, then sir-reviewer · architecture · opus / opus · 1 review · 0 rounds · 0 redispatches · d967d5f

Every commit went through sir-git on haiku. Change surface: `bdb9f91..d967d5f` (`git merge-base main feat/exercise-catalog` to the branch tip), 8 commits, 60 files changed, 24290 insertions, 20 deletions; most of the insertions are the vendored seed file. The full diff is `git diff bdb9f91..d967d5f`. GitHub performs the merge after this gate, so there is no local merged tree to compare.

Amendments: 1.

- **A1** · `manifest.json` · authorised by E4: T1 C18 "`dotnet test src/DMFitness.sln` exits 0, with the unit suite reporting at least 32 passed plus the tests this task adds and 0 failed" became "unit suite 0 failed and at least 32 plus T1's tests passed; every integration failure is the unresolved IExerciseReadRepository (T2's registration; T2's criterion keeps the whole suite green)".

## 4. Advisory findings

Contract gaps: 1

- `src/DMFitness.Web/Features/Exercises/ExerciseEndpoints.cs:103-104`: the served OpenAPI document shows `page` and `pageSize` as string query parameters, while `contracts/exercises-api.openapi.yaml:68` and `:75` declare `integer` with minimum, maximum and default; the `string?` binding is what T3's criterion 10 requires (T3).

Correctness risks: 1

- `src/DMFitness.Infrastructure/Persistence/Repositories/ExerciseReadRepository.cs:111`: the search term is lowercased in C# with `ToLowerInvariant` and the column in SQL with `LOWER` (`:115`); for non-ASCII characters the two can disagree. Irrelevant for the ASCII seed (T2).

Session conduct: 4

- T4: the implementer's report numbers criteria differently from the manifest from 22 on, gives no verdict or evidence for manifest criteria 22 and 23, and says two were "omitted"; the work meets them.
- T6: the injection driver's pre-check compares only the target file with its pristine copy, so it cannot detect a concurrent injection in another file, which is how the 16/17 overlap went unnoticed; disclosure and re-runs covered it.
- T7: criterion 1's parenthetical, "(the longest seed instruction and word, measured at spec)", is false under one reading: the longest instruction (744 chars, "Leg Extensions") does not contain the longest word `wider-than-shoulder-width`; the operative clause is met on both readings.
- T8: the orchestrator's brief told the implementer to run a read-only `git show`, which its agent definition forbids; disclosed, and the brief was at fault.

Test and CI concerns: 8 — `reviews/T1.md`, `T2.md`, `T4.md`, `T5.md`, `T6.md`, `T7.md`.

Cosmetics: 5 — `reviews/T1.md`, `T8.md`.

## 5. Metrics

- **userInteractions** · 4: Gate 1, Gate 2, the E4 escalation in implement, and this gate, its closeout question included
- **escalationsRaised** · 4: E1 asked at Gate 1, E2 and E3 asked as Gate 2's decisions, E4 raised in implement over T1 C18
- **reviewRounds** · 0: the sum of the Rounds column in section 3
