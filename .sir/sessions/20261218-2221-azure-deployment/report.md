sir-sdlc 1.0.62 — Gate 3 report — 20261218-2221-azure-deployment

**Decisions needed:** none blocking — all four escalations were answered with no deferred action; Gate 3 asks a disposition on 1 new finding in section 4. Your answers to the first 19 questions are applied below.

## 2. Acceptance criteria

103 criteria, 103 met. Every verdict is in `reviews/<task-id>.md`.

- **T1** · backend · 24 criteria · 24 met
- **T2** · backend · 20 criteria · 20 met
- **T3** · database · 17 criteria · 17 met
- **T4** · backend · 20 criteria · 20 met
- **T5** · backend · 22 criteria · 22 met

**Criteria that rest on a demonstration**

- **T1 C5, C10, C14, C15, C17** · met · injected defect, reviewer-reproduced: in one source copy, key persistence was swapped for a file-system folder, `Always` became `SameAsRequest`, `UseHsts` was removed and the `AddDataProtectionKeyEncryption` call was removed from Program.cs; the tests that failed are exactly the ones for the injected sites.
- **T1 C7, C8, C9, C19** · met · injected defect, reviewer-reproduced: in a second copy, `SetApplicationName`, `ProtectKeysWithAzureKeyVault` and `.AllowAnonymous()` were removed and the required-key throw disabled; each has a test that failed.
- **T1 C6** · met · reviewer-reproduced: with keys shared through a folder, the other-database host answered 200 instead of 401, so the control works.
- **T2 C13** · met · reviewer-reproduced: injected pool, site and binding drift was corrected and the injected https binding survived, against an in-memory IIS model. Real IIS is not exercised.
- **T2 C14** · met · amended · injected defect, reviewer-reproduced: with the `Remove` disabled, both injected variables survive; with it, both go. Amendment A2: six variables became five.
- **T2 C15, C18, C19** · met · reviewer-reproduced: both sites served in IIS Express gave 301 to the same https URL, 200 for an ACME token file over http, the five headers with the contract's values, index.html for client routes and 404 for `/assets/missing.js`.
- **T2 C16** · met · reviewer-reproduced (role part only): a tempdb probe user went from `db_owner`, `db_ddladmin` and an odd-named role to exactly reader and writer. Database, login and user creation were read, not executed.
- **T3 C7** · met · injected defect, reviewer-reproduced: 7 more faults all entered the start attempt; with the line 242 defect injected, the pool stayed Stopped after a failed bundle. The pool is faked.
- **T3 C8** · met · reviewer-reproduced: returned normally, 876 rows, 2 history rows, database dropped.
- **T3 C9** · met · reviewer-reproduced: one message with exit code 1 and the `error:` text, no stack line.
- **T3 C10** · met · injected defect: threw after 1025 ms, named the budget and left 0 processes; the mutant without `Kill()` left 1.
- **T3 C11** · met · injected defect: the SNI file was under WorkingDirectory; the mutant without that line listed no such file.
- **T3 C13** · met · injected defect, reviewer-reproduced: with real robocopy, root and nested `web.config` kept the bootstrap's content and `index.html` was logged last; removing the exclusion overwrote both.
- **T3 C15, C16, C17** · met · reviewer-reproduced: the bundle test exits 0 with the contract's bundle, exits 1 for one that does not seed, and leaves 0 databases after each run.
- **T4 C6** · met · reviewer-reproduced (the count step only): `git rev-list --count --first-parent HEAD` gives 18 and the step writes `version=0.1.18+aa9bc19`.
- **T4 C9** · met · reviewer-reproduced, unverified-environment for LocalDB: a bundle that exits 1 fails the step and the real bundle passes, run against localhost\Dev in place of LocalDB.
- **T4 C10** · met · reviewer-reproduced: the origin step gave `https://api.dmfitness.dev`; the zip step with a planted `assets/Web.Config` exits 1.
- **T4 C12** · met · reviewer-reproduced: against an `az` stub, Succeeded/0 exits 0 and every other outcome fails; forged workflow commands stayed inside the guard.
- **T4 C13** · met · reviewer-reproduced: 18 `uses:` lines, each with a 40-character hash and a tag; `gh api` returned the pinned hash for all six actions.
- **T4 C14, C15** · met · reviewer-reproduced: `compute-version.mjs` prints `0.1.57+62cb5a5`, and all four bad inputs give 0 bytes on stdout and exit 1.
- **T4 C16, C17** · met · reviewer-reproduced: `api-origin.mjs` prints `https://api.dmfitness.dev`, and both bad files give 0 bytes on stdout and exit 1.
- **T4 C20** · met · reviewer-reproduced: actionlint 1.7.12 prints nothing and exits 0, also with shellcheck 0.12.0.
- **T5 C3** · met · reviewer-reproduced: a read-only `what-if` exited 0 with "14 to create, 5 unsupported, 12 to ignore". In revision round 1, the new date command converted a live UTC start time correctly.
- **T5 C5** · met · reviewer-reproduced, again in revision round 1: with `az` and `Read-Host` stubbed, no file was left after success or an `az` failure. A killed process left 1 file, as the runbook now warns, and the new clean-up command deleted that file only. The value never appeared in the `az` arguments.
- **T5 C11** · met · reviewer-reproduced: a local Production-mode run gave the `/api/version` and `/health/ready` body shapes, `401` on `HEAD` and `400 Bad Request` for a wrong host.
- **T5 C19** · met · reviewer-reproduced: the README's command seeded a test database with 876 exercises; the database was dropped.

**Other amended criterion**

- **T5 C13** · met · amended: line 833 of the runbook, with the five variables. Amendment A3: six variables became five.

**Coverage**, as mapped at Gate 2, amended where an amendment changed a contract, and checked at Gate 3: 22 of 23 definition-of-done items met, and all 20 contract operations called or applied. A call site shows that something calls the operation, not that a user can reach it. The orchestrator's own two rows:

- **Item 21, no secret, Azure id or real IP address** · met: `node scan.mjs <repo> 62cb5a5..feat/azure-deployment`, a pattern scan written for this gate, read 4612 added lines. It found 4 GUIDs (Azure's built-in role ids), 1 IPv4 address (169.254.169.254, the Azure metadata service), 4 password assignments (the CI container's generated password), no private key and no token. Its 51 long strings are action commit hashes, code names and URL or resource paths. Run on 7 planted samples, it caught all 7.
- **Item 23, backlog rows** · applied after approval: removes "Deploy to Azure", "make the session, correlation and nonce cookies Secure in production" and "persist ASP.NET Core Data Protection keys"; adds the first production deployment and the retirement of the old `DMFitness` resource group.

**Limits**

- `unverified-environment` · T4 C9: the bundle test has not run against SQL Server LocalDB on a GitHub Windows runner.
- Every verification command ran. `npm run test:e2e`, which could not run at session setup, was run again at `ff16401`: 29 passed, exit 0. The one commit since then changes only `docs/deployment.md`.

**Human checks:** none can be made before the merge, the same count as Gate 1. Nothing has to be launched from the worktree, and the backlog holds no older open check. After the merge there are two sets:

1. **On this session's pull request.** Open its checks on GitHub. Pass: `API checks` and `Client checks` run and turn green, and the other five jobs show as skipped. Fail: any other job starts.
2. **The first production deployment.** Follow `docs/deployment.md`, steps 3 to 11, in the main checkout. This becomes the backlog row of item 23, with the reviewers' VM observations in it.

**Expect one red run on `main` right after the merge.** The deploy jobs fail at `Sign in to Azure` until step 9 of the runbook is done, and nothing on the VM changes.

## 3. What ran

Fields: task, agents, domain, models, reviews, rounds, redispatches, commit.

- **T1** · sir-backend-engineer, then sir-reviewer · backend · opus / opus · 1 review · 0 rounds · 0 redispatches · c8dcb1a
- **T2** · sir-backend-engineer, then sir-reviewer · backend · opus / opus · 1 review · 0 rounds · 0 redispatches · 5ec4c3d
- **T3** · sir-database-engineer, then sir-reviewer · database · opus / opus · 1 review · 0 rounds · 0 redispatches · aa9bc19
- **T4** · sir-backend-engineer, then sir-reviewer · backend · opus / opus · 1 review · 0 rounds · 0 redispatches · 9f2402b
- **T5** · sir-backend-engineer, then sir-reviewer · backend · opus / opus · 2 reviews · 1 round · 0 redispatches · ff16401, then 6edebe6

**Change surface:** `62cb5a5..6edebe6` on `feat/azure-deployment`, 6 commits, 52 files changed, 4612 insertions, 143 deletions. `git diff 62cb5a5..6edebe6` shows it in full. GitHub performs the merge after this gate, so there is no local merged tree to compare.

**Amendments:** 4

- **A1** (E3) · `contracts/azure-resources.md`: the pool carries "exactly the six variables" became "exactly the five variables".
- **A2** (E3) · `manifest.json`, T2 C14: six variables became five.
- **A3** (E3) · `manifest.json`, T5 C13: six variables became five.
- **A4** (E4) · `contracts/azure-resources.md`: the API's HSTS sentence now excludes a 500 written by the exception handler.

## 4. Advisory findings

Six more findings, all in the runbook, were fixed in `6edebe6` and closed by the re-review: the minimum Azure CLI version, UTC start times, the Explorer warning, deactivating a client before deleting it, the upload step names, and the leftover secret file.

contract gaps: 3

- `src/DMFitness.Web/Features/Version/VersionEndpoints.cs:48`: the handler returns the version directly, while the backend discipline has every endpoint dispatch a query, as the health endpoints do. **Dropped.**
- `infra/scripts/deploy-dmfitness.ps1:58-67`: leaving out a mandatory parameter gives PowerShell's own error and exit 1, not the contract's `[FAIL]` line. The workflow always passes them. **Dropped.**
- `infra/scripts/deploy-dmfitness.ps1:389-394`: when the bundle prints no `error:` line, the message uses the first line of standard error, which the contract does not mention. **Dropped.**

correctness risks: 9, 1 of them new

- **New, from the re-review** · `docs/deployment.md:336-341`: after the new recovery steps for a closed window, the optional command that gives up your Key Vault role fails, because its variables were set in the closed window. It fails safely, but you would keep the role.
- `infra/modules/dmfitness-runcommand-role.bicep:32-35`: the GitHub identity can run any script as LocalSystem on the VM that also hosts DM Auth (rated HIGH by the automated security review). The contract asks for this grant, and runbook step 13 states it. Step 9.1 offers required reviewers as an optional barrier. **Dropped.**
- `infra/scripts/deploy-dmfitness.ps1:265`: `Start-ApiPool` reads the pool's status outside its `try`, so if that read throws after a failed deploy, the pool is never asked to start and the API stays down. The `[FAIL]` line says so. **Carried.**
- `infra/scripts/deploy-dmfitness.ps1:89, 93, 165, 474`: the step budgets can add up to more than the Run Command's 900 seconds, and a cut-off after the pool stop leaves the API down. Runbook step 12.4 covers it. **Dropped.**
- `infra/scripts/bootstrap-dmfitness.ps1:411-420`: after a host name change, the old http binding stays on the site. Runbook step 12.8 removes it by hand. **Dropped.**
- `infra/modules/dmfitness-keyvault.bicep:33-35`: the vault has no purge protection, so a purged Data Protection key is lost and every session ends. Same as DM Auth; runbook step 12.7 warns about it. **Dropped.**
- `infra/scripts/bootstrap-dmfitness.ps1:272-274`: if SQL Server Express is stopped, the bootstrap fails instead of starting it, as DM Auth's does. Runbook step 4.3 covers it. **Dropped.**
- `.github/workflows/ci-cd.yml:216, 364`: re-running an old run of `main` deploys older code over newer. Runbook step 12.5 uses this as the quick rollback and warns about it. **Dropped.**
- `.github/workflows/ci-cd.yml:283, 421`: if creating the Run Command fails, the next step prints the previous deploy's result, possibly a success, beside the real error. The job still fails, and runbook step 12.2 warns about it. **Dropped.**

session conduct: 1

- T4's scratch checker `structure.py` is narrower than its report implied: 4 broken workflow copies still passed it. The reviewer judged the criteria from the workflow itself, so no verdict rests on it. **Carried to the lessons file.**

cosmetics: 1, in `reviews/T5.md`.

From the spec: adopting the `DMAuth.AspNetCore` package. **Carried.**

## 5. Metrics

- `userInteractions`: 5
- `escalationsRaised`: 4
- `reviewRounds`: 1 (T5, the runbook fixes you chose at this gate)
