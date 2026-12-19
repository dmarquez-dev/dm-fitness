<!-- frozen: 20261218-2221-azure-deployment, Gate 2 -->

# PowerShell scripts

All three run under Windows PowerShell 5.1 and are ASCII only. The first two run as LocalSystem
through a managed Run Command, whose output keeps only the last 4 KB.

## Output protocol of the two VM scripts

- A completed step writes `[OK] <step>`, with an optional detail in parentheses.
- A failure writes one line, `[FAIL] <step>: <reason>`, and the script exits 1.
- Success ends with `[OK] bootstrap-dmfitness` or `[OK] deploy-dmfitness`, and exit 0.
- No token, query string or secret is ever written.

## `infra/scripts/bootstrap-dmfitness.ps1`

| Parameter | Type | Required | Value passed by the template |
|---|---|---|---|
| `ApiHostName` | string | yes | `apiHostName` |
| `SpaHostName` | string | yes | `spaHostName` |
| `KeyVaultUri` | string | yes | `keyVaultUri` |
| `DataProtectionKeyId` | string | yes | `dataProtectionKeyId` |
| `DmAuthAuthority` | string | yes | `dmAuthAuthority` |
| `SpaWebConfigBase64` | string | yes | `infra/iis/dmfitness-spa.web.config`, base64 |

Steps, in order: `log`, `prerequisites`, `parameters`, `app pools`, `API environment variables`,
`sites`, `API HTTP to HTTPS redirect`, `SPA web.config`, `database`, `bootstrap-dmfitness`.

When `C:\ProgramData\DMBootstrap` does not exist, it fails at `log` and changes nothing. It never
creates or removes an `https` binding. A re-run with the same parameters leaves the same state.

## `infra/scripts/deploy-dmfitness.ps1`

| Parameter | Type | `Api` | `Spa` |
|---|---|---|---|
| `Target` | string, `Api` or `Spa`, case-sensitive | required | required |
| `PackageUrl` | string, absolute `https` URL on a host ending in `.blob.core.windows.net`, no query string, no user information | required | required |
| `PackageSha256` | string, 64 hexadecimal characters, case ignored | required | required |
| `BundleUrl` | string, same rules as `PackageUrl` | required | must be empty or absent |
| `BundleSha256` | string, same rules as `PackageSha256` | required | must be empty or absent |

Steps, in order: `parameters`, `startup`, `download`, `verify`, `extract`, `package`, then
`migrations` and `api site` for `Api`, or `spa site` for `Spa`, then `deploy-dmfitness`.

Guarantees:

- Nothing on the machine changes before `parameters` passes. No pool and no site folder is touched
  before `package` passes. `package` requires `DMFitness.Web.dll` and `web.config` at the root of the
  API package, and `index.html` at the root of the SPA package.
- `migrations` runs after pool `DMFitnessApi` has stopped and before any file under the API's site
  folder changes. A failure to stop the pool is reported as `api site`.
- After the pool has been stopped, every failure first tries to start it, and the reason says whether
  that worked. A failed `migrations` step therefore leaves the old API files in place, running.
  Migrations that completed before the failing one stay applied.
- `spa site` never copies or deletes a `web.config`, deletes nothing, and copies `index.html` last.

### Running the bundle

Function `Invoke-MigrationBundle`, which reads nothing but its parameters, so it can be extracted and
run on its own:

| Parameter | Type | Meaning |
|---|---|---|
| `Path` | string | the bundle executable |
| `ConnectionString` | string | passed as `--connection` |
| `WorkingDirectory` | string | holds the bundle's output files and its self-extraction folder |
| `TimeoutSeconds` | int | budget for the whole run; the deploy passes 300 |

- Bundle arguments: `--no-color --prefix-output --connection <ConnectionString>`.
- Bundle environment: `ASPNETCORE_ENVIRONMENT=Production`, and `DOTNET_BUNDLE_EXTRACT_BASE_DIR` set to a
  folder under `WorkingDirectory`, because LocalSystem's own temporary folder is shared.
- Standard output and standard error go to files under `WorkingDirectory`. Output on standard error is
  not by itself a failure. The bundle writes its errors to standard output, on lines that start with
  `error:`.
- Returns normally only when the bundle exits 0 within the budget.
- Throws when the exit code is not 0: the message carries the exit code and the text of the `error:`
  lines, at most 1000 characters of it.
- Throws when the budget is spent: the message names the budget, and the process is gone.
- The deploy's connection string is
  `Server=.\SQLEXPRESS;Database=DMFitness;Integrated Security=SSPI;TrustServerCertificate=True;Connect Timeout=60`.

## `.github/scripts/test-migration-bundle.ps1`

Proves a built bundle on the operating system it targets.

| Parameter | Type | Required | Meaning |
|---|---|---|---|
| `BundlePath` | string | yes | the bundle executable |
| `ServerConnectionString` | string | yes | a SQL Server connection string with no database keyword, for an account that can create databases |

It creates a database named `DMFitness_Test_` followed by 32 lowercase hexadecimal digits, runs the
bundle on it twice, and drops it whatever happened. It exits 0 only when both runs exit 0, the first
leaves one `Exercises` row per record of
`src/DMFitness.Infrastructure/Persistence/Seed/exercises.json` and creates `DataProtectionKeys`, and the
second changes no `Exercises` row and no `__EFMigrationsHistory` row. Otherwise it prints the reason and
exits 1. It touches no other database.
