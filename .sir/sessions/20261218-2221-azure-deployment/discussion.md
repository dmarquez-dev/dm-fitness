# azure-deployment

Make DM Fitness deployable to the shared VM `vm-shared` the way DM Auth is: its Azure resources
defined in Bicep, every merge to `main` tested and then deployed by GitHub Actions, and the API
hardened for production and signing in against `https://api.auth.dmauth.dev`.

## Context

- The user is getting DM Fitness ready for v1 with DM Auth integration, and wants DM Auth used as
  the frame of reference for the final implementation and deployment: the shared Azure VM, the
  CI/CD steps and the like. The rest of the backlog follows in later sessions.
- PR mode · gh ready. `preflight` found no CLAUDE.md override. Auto-memory overrides the PR
  closeout at `memory/conventions-must-match-best-practice.md:18`; this session follows the
  plugin. That line is about the `dm-conventions` repository.

### The reference: DM Auth, read at dm-auth `80fedb4`

- Runbook `../dm-auth/docs/deployment.md`; ADR-011 (shared Windows VM, IIS, SQL Server Express,
  Bicep) and ADR-012 (GitHub Actions, managed Run Command, private blob staging) in
  `../dm-auth/docs/architecture-decisions.md`. Both say DM Fitness will share the host.
- Templates: `../dm-auth/infra/dmauth.bicep`, `infra/dmauth.bicepparam`, `infra/modules/dmauth-*.bicep`.
  The shared VM, network and Log Analytics workspace come from `infra/shared.bicep` and are read
  by name (`vm-shared`, `log-shared`, in `rg-shared`).
- Scripts: `infra/scripts/bootstrap-dmauth.ps1` (pools, pool environment variables, sites, http to
  https redirect, SPA web.config, database, login and roles) and `infra/scripts/deploy-dmauth.ps1`
  (download by managed identity, digest check, stop pool, migrate, mirror, start pool). SPA
  headers and fallback: `infra/iis/dmauth-spa.web.config`.
- Workflow: `../dm-auth/.github/workflows/ci-cd.yml`, with `.github/scripts/compute-version.mjs`
  and `.github/scripts/check-api-origin.mjs`. The actions are pinned by commit hash.
- Data Protection keys are stored in the database and protected with a Key Vault key, with a fixed
  application name (`src/DMAuth.Infrastructure/DependencyInjection.cs:65-74`). HSTS is two years
  with subdomains, outside Development (`src/DMAuth.Web/Program.cs:258-278`).
- The custom role `DM Auth VM Run Command Operator` lives in `rg-shared` and is declared by
  `infra/modules/dmauth-runcommand-role.bicep`.

### Live state, read 2026-12-18, read-only

- `https://api.auth.dmauth.dev/.well-known/openid-configuration` answers, with issuer
  `https://api.auth.dmauth.dev`; `/api/version` returns `1.0.61+80fedb4`.
- `vm-shared` carries four managed Run Commands, all DM Auth's or the host's (`az resource list`);
  ADR-012 gives a limit of 25. Its lowest `Available Memory Bytes` over the last 24 hours was
  1,819,279,360 (`az monitor metrics list`, PT1H, Minimum).
- The old resource group `DMFitness` (westus) still runs two web apps, with App Service plans B1
  and F1, and a Cosmos DB account. `https://dmfitness.io/` answers 200 from it. `rg-dmfitness`
  does not exist.
- `dmfitness.dev` uses Cloudflare's name servers (kirk and ophelia) and has no A record;
  `app.dmfitness.dev` does not exist. `auth.dmauth.dev` resolves straight to a public IP address
  rather than through Cloudflare's proxy.
- The dm-fitness repository is private. `gh api repos/dmarquez-dev/dm-fitness/rulesets` answers
  403 "Upgrade to GitHub Pro or make this repository public". GitHub's documentation says
  environment secrets in a private repository need Pro, Team or Enterprise. dm-auth is public and
  has the environment `production` and the ruleset `main`.

### DM Fitness at `62cb5a5`

- `src/DMFitness.Web/Program.cs` calls neither `UseHsts` nor `UseHttpsRedirection`. No Data
  Protection call exists under `src/` (grep for `DataProtection`). All three cookies use
  `CookieSecurePolicy.SameAsRequest`
  (`src/DMFitness.Web/Common/Authentication/AuthenticationServiceCollectionExtensions.cs`).
- `KeyVault:Required` is `true` outside Development, and the vault is read with the VM's
  system-assigned identity (`src/DMFitness.Web/Common/Configuration/KeyVaultConfiguration.cs`).
  Settings the API needs: `KeyVault:Uri`, `ConnectionStrings:FitnessDb`,
  `Authentication:DmAuth:Authority`, `:ClientId`, `:ClientSecret`, `Cors:AllowedOrigins`.
- The catalog is seeded by `UseSeeding` and `UseAsyncSeeding`
  (`src/DMFitness.Infrastructure/Persistence/FitnessDbContext.cs:31-40`). EF Core's documentation
  (data-seeding, "Configuration options UseSeeding") says seeding runs on `Migrate`,
  `dotnet ef database update` and migration bundles, and never from an SQL script run by an
  external tool, and recommends a bundle for an automated deployment that must run it.
- `.github/workflows/ci.yml` has two jobs, `api` (with a SQL Server 2025 container) and `client`.
  It runs on pull requests and by hand, not on a push to `main`.

## Decisions

- D1. Track: Standard (Gate 1, user confirmed). Branch type `feat`.
- D2. E1, host names (raised and answered at Gate 1, reason `external-contract`). The user's
  answer, outside the menu: a newly registered domain, `dmfitness.dev`. **The SPA is served at
  `dmfitness.dev` and the API at `api.dmfitness.dev`.** The gate's answer said `app.` for the API;
  the user corrected it to `api.` right after the gate, as a typo. Options as presented, ranked:
  1. `app.dmfitness.io` and `api.dmfitness.io`
  2. `dmfitness.io` and `api.dmfitness.io`
  3. `fitness.dmauth.dev` and `api.fitness.dmauth.dev`

  Follows from the answer: the production redirect URI is `https://api.dmfitness.dev/signin-oidc`;
  the allowed origin is `https://dmfitness.dev`; the two hosts are same-site, so the Lax session
  cookie works. The host names are template parameters, committed in the `.bicepparam` file.
  `dmfitness.io` is not used, so nothing about the old app has to change for the cutover.
- D3. E2, repository visibility (raised and answered at Gate 1, reason `expensive-to-reverse`):
  **make the repository public**, as DM Auth's is. The gate's answer was to stay private; right
  after it the user changed that, if public access is required for a production environment like
  DM Auth's, with a secrets scan first. It is required on the current GitHub plan (see Live
  state). Options as presented, ranked: 1. stay private; 2. make it public, as DM Auth is; 3. stay
  private and upgrade to GitHub Pro. Follows from the answer: mirror DM Auth's GitHub setup. The
  OIDC federated credential's subject is `repo:dmarquez-dev/dm-fitness:environment:production`,
  the three Azure ids are secrets of the `production` environment, whose deployment branch policy
  is `main` only, and a ruleset `main` is committed at `.github/rulesets/main.json` and applied by
  the user from the runbook. Everything committed is written for a public reader: no password,
  private key, subscription id or real IP address. The visibility switch is a GitHub setting, so
  the user makes it, per D5, before the runbook's GitHub setup.

  **Done: the user made the repository public on 2026-12-18**, and `gh api` confirmed it at 22:52Z,
  so the private-repository facts under Live state are history. The rulesets endpoint now answers
  with an empty list. The user then turned on secret scanning and push protection, confirmed at
  22:53Z with no alerts, though GitHub's first scan of the history may not have finished by then.
  The runbook records both as settings to keep. Dependabot security updates are disabled.
  Workflows from forks need approval for first-time contributors only.

  Secrets scan, 2026-12-18, at `62cb5a5`: no secret found. A pattern and entropy script written for
  this session (not a dedicated scanner such as gitleaks) read all 350 blobs reachable from any
  ref, all commit messages and this session's files. Its four findings are three configuration key
  names and an all-zero Application Insights placeholder. All 11 pull request heads on GitHub are
  in `main`'s history, the logs of the six CI runs matched no credential pattern beyond the
  workflow's own commands, and there are no workflow artifacts. Commits carry only GitHub no-reply
  addresses. Not secret, but public after the switch: the local path `C:/Users/dmarq` in the
  `.sir` records. The repository has no licence file. Commits made after `62cb5a5` are not covered.
- D4. Deployment moves ahead of the remaining MVP features, although the roadmap lists it last in
  milestone 3 (`docs/roadmap.md:63`). v1 still means all of milestone 3. The roadmap is updated to
  say so (Gate 1 default, accepted).
- D5. This session changes nothing in Azure, DNS, GitHub settings or DM Auth. It writes code and a
  runbook, and the user runs the runbook. Read-only Azure reads and `what-if` are allowed (Gate 1
  default, accepted).
- D6. DM Fitness gets its own resource group `rg-dmfitness` and resources, mirroring `rg-dmauth`:
  Key Vault, Data Protection key, Application Insights on `log-shared`, GitHub OIDC identity,
  private staging storage, and its own Run Command grant on `vm-shared`. The VM is referenced,
  never redefined. The shared templates stay in dm-auth, whose backlog already plans to move them
  (Gate 1 default, accepted).
- D7. On the VM: sites and pools `DMFitnessApi` and `DMFitnessSpa`, and a database `DMFitness` on
  the existing `.\SQLEXPRESS`, with the API's pool identity limited to `db_datareader` and
  `db_datawriter`, as DM Auth's is. The VM is not resized.
- D8. Migrations and seeding are applied on each API deploy by an EF Core migration bundle built
  in CI for Windows x64, not by DM Auth's SQL script, because a script would leave the exercise
  catalog empty. It runs before the new API code starts. The spec phase settles how the bundle is
  built, staged, verified and run.
- D9. Production hardening: session, correlation and nonce cookies always Secure outside
  Development; HSTS outside Development; Data Protection keys stored in the database and protected
  with the Key Vault key, as DM Auth does, which adds one migration. Backlog line 22 also asks
  whether the cookie keeps the tokens or moves them to a server-side ticket store: keep them in
  the cookie, which is what `DMAuth.AspNetCore` does as well.
- D10. CI becomes CI/CD: the current tests stay and gate everything; package and deploy jobs run
  only on `refs/heads/main`; the API and the SPA deploy separately; each build carries a version
  that the API reports, as DM Auth's `/api/version` does.
- D11. `DMAuth.AspNetCore` is not adopted here. Its session
  (dm-auth `20261218-0016-dotnet-client-package`) is in review, and nuget.org answers 404 for it.
  Adoption is the next session and takes backlog lines 18, 19 and 20 with it. Known gap until
  then: `DmAuthTokenClient.RevokeAsync` sends no client credentials, so DM Auth refuses the
  revocation at sign-out (that session's discussion, checked there at `62cb5a5`). The local
  session still ends.
- D12. The old `DMFitness` resource group is not touched. Retiring it becomes a backlog row
  (Gate 1 default, accepted).
- D13. Human checks: none before the merge. The first production deployment and the production
  sign-in round trip can only happen after it, so they become one backlog row with exact steps.
- D14. Backlog lines this session closes when done: 16 (deploy to Azure), 21 (Secure cookies,
  HTTPS, HSTS) and 22 (Data Protection keys, ticket store choice). Line 16 names Azure SQL; the
  shared VM's SQL Server Express replaces it, per D7.
- D15. Dispatch models: architect, implementers and reviewer on opus, `sir-git` on haiku.
