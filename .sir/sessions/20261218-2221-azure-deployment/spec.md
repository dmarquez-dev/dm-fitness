# Azure deployment

Make DM Fitness deployable to the shared VM `vm-shared` the way DM Auth is: resources in Bicep, every
merge to `main` tested and then deployed by GitHub Actions, and an API hardened for production that
signs in against `https://api.auth.dmauth.dev`.

## Context

DM Fitness runs only on a developer machine today. DM Auth is live on `vm-shared` with a working
Bicep, Run Command and GitHub Actions setup, and its ADR-011 and ADR-012 say DM Fitness will share
that host. This session mirrors that setup for `dmfitness.dev` (SPA) and `api.dmfitness.dev` (API).
It writes code and a runbook only: the user runs the runbook after the merge.

## Definition of done

1. `infra/dmfitness.bicep` and `infra/dmfitness.bicepparam` compile with no error and no warning.
2. The template declares `rg-dmfitness` with a Key Vault, a Data Protection key, Application Insights
   on `log-shared`, a GitHub OIDC identity with subject
   `repo:dmarquez-dev/dm-fitness:environment:production`, and private staging storage that accepts no
   shared key and no anonymous access.
3. The template references `vm-shared` and `log-shared` as existing resources and redefines neither.
4. The GitHub identity can write packages to the staging container, read `vm-shared`, and create and
   read its Run Commands, and holds no other grant; the VM's identity can read the packages, read the
   vault's secrets and wrap and unwrap with the Data Protection key.
5. A bootstrap script, delivered as a Run Command by the template, configures the pools and sites
   `DMFitnessApi` and `DMFitnessSpa`, the API's settings, the http to https redirects, the SPA's
   `web.config` and the database `DMFitness` on `.\SQLEXPRESS`, with the API pool's identity in
   `db_datareader` and `db_datawriter` only, and changes nothing of DM Auth's. A re-run
   with the same parameters leaves the same state.
6. A deploy script downloads a package as the VM's managed identity, refuses it when its SHA-256
   differs, and deploys the API or the SPA to its own site.
7. An API deploy runs the EF Core migration bundle, built in CI for Windows x64 and digest-checked,
   after the API pool stops and before the new files are copied; a failing bundle leaves the old API
   files in place and the pool started, and the migrations completed before the failing one applied.
8. Running the bundle on an empty database creates the schema and seeds the 876 exercises, and
   running it again changes nothing.
9. The SPA's `web.config` sends a Content-Security-Policy that admits only its own origin and the
   API's, HSTS and the other security headers DM Auth's sends, and falls back to `/index.html`.
10. Outside Development, the session, correlation and nonce cookies are always `Secure`; in
    Development they stay as they are.
11. Outside Development, HTTPS responses carry `Strict-Transport-Security`; in Development they do not.
12. Data Protection keys are stored in the `DMFitness` database under a fixed application name and
    protected with the Key Vault key when one is configured, through one new migration; an API
    with `KeyVault:Required` true and no Key Vault key configured stops at startup.
13. A session cookie issued by one API host is accepted by a second, separately built host that shares
    the database.
14. `GET /api/version` answers anonymously with the build's version.
15. A pull request runs the API and client checks that run today, and no package or deploy job, and
    reads no secret.
16. A push to `main` runs the same checks, then packages and deploys the API and the SPA separately;
    nothing deploys unless the checks passed, and a newer push never cancels a deploy in progress.
17. A deploy job fails when the script on the VM fails.
18. The ruleset `main` is committed at `.github/rulesets/main.json`, requires a pull request, the CI
    checks by the names the workflow reports, and merge commits.
19. `docs/deployment.md` takes the user from nothing to a working sign-in on `https://dmfitness.dev`:
    Azure, the DM Auth client registration, secrets, DNS, certificates, GitHub setup, the first
    deployment, post-deploy checks and routine operation.
20. The README and the roadmap describe the deployment as it is, and the roadmap says deployment was
    moved ahead of the remaining MVP features.
21. No committed file holds a password, a private key, a client secret, a subscription or tenant id,
    or a real IP address.
22. `dotnet build` reports no known-vulnerable package.
23. `.sir/backlog.md` loses the rows "Deploy to Azure, roadmap milestone 3 feature 10", "make the
    session, correlation and nonce cookies Secure in production" and "persist ASP.NET Core Data
    Protection keys", and gains one row for the first production deployment with its sign-in check and
    one for retiring the old `DMFitness` resource group.

## Scope

Everything above, in this repository only. Added by the user at Gate 2:

- `Microsoft.Bcl.Cryptography` is pinned at the fixed version, and the Microsoft packages at 10.0.15 are
  raised to 10.0.16 (item 22).
- `.github/dependabot.yml` asks for weekly updates of the GitHub Actions versions.
- The new workflow passes actionlint 1.7.12, which is downloaded to scratch and never committed.

### Not in scope

- Any change to Azure, DNS, GitHub settings or DM Auth. The user makes those from the runbook.
- Adopting the `DMAuth.AspNetCore` package, and the sign-in fixes that come with it (a missing
  `expires_at`, concurrent refreshes, `OnRemoteFailure`). That is the next session.
- Retiring the old `DMFitness` resource group or using `dmfitness.io`.
- Resizing the VM or moving the shared templates out of dm-auth.
- The remaining MVP features.

## Assumptions

| Question | Answer | Rung | Evidence |
|---|---|---|---|
| How are migrations and the seed applied in production? | An EF Core migration bundle, staged as its own blob beside the API package and digest-checked | 3 | https://learn.microsoft.com/ef/core/managing-schemas/migrations/applying (bundles recommended for automated deployment; they run `UseSeeding`) |
| Self-contained or framework-dependent bundle? | Framework-dependent, `win-x64`: 48.7 MB against 122.1 MB, and one .NET runtime to patch, the one the API already needs | 1 | architect's build of both; run twice on an empty database, 876 rows, second run a no-op |
| Where is the bundle built and proven? | On a Windows runner, run twice against its SQL Server LocalDB before upload | 3 | `actions/runner-images` Windows2025-Readme.md lists the component `Microsoft.VisualStudio.Component.SQL.LocalDB.Runtime`; not tried on a runner |
| How do the tests run once keys live in the database? | The base test host keeps keys in memory, replaced in the test project only; the SQL Server tests use the production registration | 1 | `tests/DMFitness.Tests.Integration/Common/DMFitnessApiFactory.cs` (unreachable database); 29 tests failed without it, 0 with it |
| Where does the http to https redirect live? | In IIS, as DM Auth's does, not `UseHttpsRedirection`: the API only ever sees HTTPS | 1 | `../dm-auth/infra/scripts/bootstrap-dmauth.ps1`, step "API HTTP to HTTPS redirect" |
| HSTS value? | Two years with subdomains, as DM Auth sends | 1 | `../dm-auth/src/DMAuth.Web/Program.cs:259-262` |
| How does the SPA build get the API's address? | Derived from `infra/dmfitness.bicepparam`, so there is no GitHub variable to set or mismatch. Departs from DM Auth | 4 | judgment; the host is already committed there (D2) |
| Which Run Command role? | DM Fitness's own, so neither application's template can change the other's | 1 | D6; `../dm-auth/infra/modules/dmauth-runcommand-role.bicep` |
| Where are packages staged on the VM? | `C:\ProgramData\DMBootstrap\deploy-dmfitness`, because DM Auth's script deletes and recreates `deploy\api` and `deploy\spa` | 1 | `../dm-auth/infra/scripts/deploy-dmauth.ps1:393-395` |
| Which hosts does the API answer? | `AllowedHosts` is set to the API host in production, because the sign-in redirect URI is built from the Host header. DM Auth does not do this | 1 | `src/DMFitness.Web/appsettings.json:8` is `*` |
| Does the SPA work under DM Auth's Content-Security-Policy? | Yes, unchanged | 1 | architect's production build in Chromium: four pages and the sign-in navigation, no violation; a control policy was blocked |
| Version number? | `0.1.<commit count>+<sha>`, because v1 is all of milestone 3 | 4 | D4 |
| Which `dotnet-ef`? | Pinned in `.config/dotnet-tools.json`, so the README's global-tool steps change | 1 | `../dm-auth/.config/dotnet-tools.json` |
| Can tasks build at the same time? | No: `obj/` and `bin/` are shared in one worktree, so every task that builds .NET is ordered. Injected defects in `src/` come only from T1, and only T2, which reads nothing there, runs beside it | 1 | `dependsOn` in `manifest.json` |
| Does a newer push replace a waiting deploy? | Yes, GitHub's default. A running deploy is never cancelled | 3 | https://docs.github.com/en/actions/concepts/workflows-and-actions/concurrency |

## Contracts

- [`contracts/azure-resources.md`](contracts/azure-resources.md): resource names, outputs, grants, names
  on the VM, every production setting with its source, SPA headers.
- [`contracts/scripts.md`](contracts/scripts.md): parameters, steps, output and failure behaviour of the
  three PowerShell scripts.
- [`contracts/pipeline.md`](contracts/pipeline.md): build version, `dotnet-ef` pin, bundle command, helper
  scripts, workflow jobs, check names, secrets, blob names.
- [`contracts/version-api.openapi.yaml`](contracts/version-api.openapi.yaml): `GET /api/version`.

## Open questions

- Which .NET 10 runtime `vm-shared` has. The user checks it from the runbook before the first
  deployment: 10.0.16 fixes CVE-2026-128145, and DM Auth runs on the same runtime.
- Whether the first production deployment and sign-in work. The user checks them from the runbook after
  the merge (D13).
