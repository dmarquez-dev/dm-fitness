# Coverage

Item numbers are those of the definition of done in `spec.md`.

| Item | Covering task | Gate 2 | End state |
|---|---|---|---|
| 1. Template and parameter file compile cleanly | T2 | covered | met: T2 20/20 met |
| 2. `rg-dmfitness` resources declared | T2 | covered | met: T2 20/20 met |
| 3. `vm-shared` and `log-shared` only referenced | T2 | covered | met: T2 20/20 met |
| 4. Least grants for the GitHub and VM identities | T2 | covered | met: T2 20/20 met |
| 5. Bootstrap script | T2 | covered | met: T2 20/20 met |
| 6. Deploy script: managed identity, digest, own site | T3 | covered | met: T3 17/17 met |
| 7. Bundle runs after the pool stop, before the copy | T3 (script), T4 (build and staging) | covered | met: T3 17/17 met, T4 20/20 met |
| 8. Bundle creates, seeds 876 exercises, second run is a no-op | T3 (proof), T4 (CI run) | covered | met: T3 17/17 met, T4 20/20 met; LocalDB on the runner is unverified-environment (T4 criterion 9) |
| 9. SPA headers and fallback | T2 | covered | met: T2 20/20 met |
| 10. Cookies always Secure outside Development | T1 | covered | met: T1 24/24 met |
| 11. HSTS outside Development | T1 (API), T2 (SPA) | covered | met: T1 24/24 met, T2 20/20 met; a 500 written by the exception handler is excluded by A4 |
| 12. Data Protection keys in the database, protected by Key Vault | T1 | covered | met: T1 24/24 met |
| 13. Session cookie accepted by a second host | T1 | covered | met: T1 24/24 met |
| 14. `GET /api/version` | T1 | covered | met: T1 24/24 met |
| 15. Pull request runs the checks only, reads no secret | T4 | covered | met: T4 20/20 met |
| 16. Push to `main` tests, then deploys both separately | T4 | covered | met: T4 20/20 met |
| 17. Deploy job fails when the VM script fails | T4 | covered | met: T4 20/20 met |
| 18. Ruleset `main` | T4 | covered | met: T4 20/20 met |
| 19. Runbook | T5 | covered | met: T5 22/22 met |
| 20. README and roadmap | T5 | covered | met: T5 22/22 met |
| 21. No secret, Azure id or real IP address committed | orchestrator for the whole diff; T2 and T5 for their own files | orchestrator's, because no task sees the whole diff: at Gate 3, a pattern scan of every line the branch adds, its command and output recorded in `report.md` | met: the scan read 4612 added lines of `62cb5a5..6edebe6` and found no secret, Azure id or real IP address; its control caught 7 of 7 planted samples; details in `report.md` |
| 22. No known-vulnerable package | T1 | covered; the user chose to pin the fixed package and raise the others | met: T1 24/24 met |
| 23. Backlog rows removed and added | orchestrator | orchestrator's, because Gate 3 edits the backlog: the diff of `.sir/backlog.md`, recorded in `report.md` | met: applied after approval; 3 rows removed and 4 added, 2 of them this item's and 2 carried at Gate 3 |

| Operation | Implementing task | Consuming task | Gate 2 | End state |
|---|---|---|---|---|
| `GET /api/version` (`getVersion`) | T1 | T5 (post-deploy check) | covered | called: `docs/deployment.md`, step 11.1 |
| `KeyVault:DataProtectionKeyId` | T1 | T2 (pool variable) | covered | applied: `infra/scripts/bootstrap-dmfitness.ps1` sets `KeyVault__DataProtectionKeyId` |
| Template outputs | T2 | T5 | covered | applied: `docs/deployment.md`, steps 4 and 9.2 |
| Pool environment variables | T2 | T5; the API at runtime | covered | applied: `docs/deployment.md`, step 12.6; the keys are in `src/DMFitness.Web/appsettings.json` |
| Vault secret names | T2 | T5; the API at runtime | covered | applied: `docs/deployment.md`, step 6 |
| Pools, sites, folders and database on the VM | T2 | T3 | covered | applied: the constants of `infra/scripts/deploy-dmfitness.ps1` |
| `param apiHostName` line | T2 | T4 (`api-origin.mjs`) | covered | applied: `.github/scripts/api-origin.mjs` |
| SPA response headers | T2 | T5 (post-deploy check) | covered | applied: `docs/deployment.md`, step 11.2 |
| `bootstrap-dmfitness.ps1` parameters | T2 | T2 (its own template), T5 documents the result | covered | called: `infra/modules/dmfitness-bootstrap.bicep` (second search) |
| `deploy-dmfitness.ps1` parameters | T3 | T4 | covered | called: `.github/workflows/ci-cd.yml` |
| `Invoke-MigrationBundle` | T3 | T3 (its own deploy script); the T3 reviewer runs it alone | covered; consumed only inside its own task, kept because the criteria run it on its own; predicted `called` | called: `infra/scripts/deploy-dmfitness.ps1` (second search); prediction confirmed |
| `test-migration-bundle.ps1` | T3 | T4 (`package-api`) | covered; predicted `called` | called: `.github/workflows/ci-cd.yml`; prediction confirmed |
| `DmFitnessMajorMinorVersion` | T1 | T4 (`compute-version.mjs`) | covered | applied: `.github/scripts/compute-version.mjs` |
| `dotnet-ef` pin in `.config/dotnet-tools.json` | T1 | T3, T4, T5 | covered | applied: `.github/workflows/ci-cd.yml` and `README.md` run `dotnet tool restore` |
| Migration bundle command | T4 | T3, T4 | covered | applied: `.github/workflows/ci-cd.yml`, step "Build the migration bundle" |
| `compute-version.mjs` | T4 | T4 (its own workflow), T5 documents it | covered; predicted `called` | called: `.github/workflows/ci-cd.yml` (second search); prediction confirmed |
| `api-origin.mjs` | T4 | T4 (its own workflow), T5 documents it | covered; predicted `called` | called: `.github/workflows/ci-cd.yml` (second search); prediction confirmed |
| Job names and check names | T4 | T4 (ruleset), T5 | covered | applied: `.github/rulesets/main.json`, `README.md`, `docs/deployment.md` |
| `production` environment secrets | T4 | T5 | covered | applied: `docs/deployment.md`, step 9.2 |
| Staged blob names | T4 | T4 (its own deploy jobs) | covered | applied: `.github/workflows/ci-cd.yml`, both upload steps |
