<!-- frozen: 20261218-2221-azure-deployment, Gate 2 -->

# Build version, bundle build and workflow

## Build version

- Property `DmFitnessMajorMinorVersion` in `Directory.Build.props`, value `0.1`. It is declared there and
  nowhere else, as exactly one element holding `<digits>.<digits>`.
- A build given no version has the informational version `0.1.0-dev`.
- The workflow passes `-p:InformationalVersion=<version>` to `dotnet publish`, and the assembly carries
  that value unchanged, with nothing appended by the SDK.

## The `dotnet-ef` tool

Pinned in `.config/dotnet-tools.json`, at the version of `Microsoft.EntityFrameworkCore.Design` that
`src/DMFitness.Infrastructure/DMFitness.Infrastructure.csproj` references. With that manifest present,
`dotnet ef` needs `dotnet tool restore` first, even where a global `dotnet-ef` is installed.

## The migration bundle

Framework-dependent, for `win-x64`. It needs the .NET 10 runtime, which the Hosting Bundle on
`vm-shared` provides for the API too. Built from the repository root, after `dotnet tool restore` and a
restore of the solution, with `ASPNETCORE_ENVIRONMENT=Production`:

```
dotnet ef migrations bundle --project src/DMFitness.Infrastructure --startup-project src/DMFitness.Infrastructure --configuration Release --target-runtime win-x64 --output <folder>/efbundle.exe
```

It reads no application setting and no secret, and opens no database connection while it is built.

## Helper scripts

Both use Node built-ins only. On invalid input each prints nothing on standard output, prints a
one-line reason on standard error, and exits 1.

| Command | Standard output on success |
|---|---|
| `node .github/scripts/compute-version.mjs <props file> <first-parent commit count> <commit sha>` | `MAJOR.MINOR.<count>+<first 7 characters of the sha>` |
| `node .github/scripts/api-origin.mjs <bicepparam file>` | `https://<apiHostName>` |

`compute-version.mjs` refuses: a props file that cannot be read, a property that is missing, duplicated
or not `<digits>.<digits>`, a count that is not all digits, and a sha that is not 7 to 40 lowercase
hexadecimal characters. `api-origin.mjs` refuses: a file that cannot be read, and a file without exactly
one `param apiHostName = '<host>'` line (LF or CRLF).

## Workflow

`.github/workflows/ci-cd.yml`, name `CI/CD`, replacing `.github/workflows/ci.yml`. Triggers:
`pull_request` into `main`, `push` to `main`, `workflow_dispatch`.

| Job id | Job name | Runs on | Runs when | Needs |
|---|---|---|---|---|
| `api` | `API checks` | Ubuntu | every run | |
| `client` | `Client checks` | Ubuntu | every run | |
| `version` | `Compute the version` | Ubuntu | `refs/heads/main` | |
| `package-api` | `Package the API` | Windows | `refs/heads/main` | `api`, `client`, `version` |
| `deploy-api` | `Deploy the API to vm-shared` | Ubuntu | `refs/heads/main` | `package-api` |
| `package-spa` | `Package the SPA` | Ubuntu | `refs/heads/main` | `api`, `client`, `version` |
| `deploy-spa` | `Deploy the SPA to vm-shared` | Ubuntu | `refs/heads/main` | `package-spa` |

- Check names the ruleset requires: `API checks` and `Client checks`.
- The deploy jobs run in the GitHub environment `production`, in the concurrency groups `deploy-api` and
  `deploy-spa`, which never cancel a run in progress.
- Secrets, all of the environment `production` and read by the deploy jobs only: `AZURE_CLIENT_ID`,
  `AZURE_TENANT_ID`, `AZURE_SUBSCRIPTION_ID`. The workflow uses no repository secret and no GitHub
  variable.
- Staged blobs: `api/<sha>-<run id>-<run attempt>.zip`, the same name with `.exe` for the bundle, and
  `spa/<sha>-<run id>-<run attempt>.zip`.
- Run Command timeout: 900 seconds.
- A deploy job succeeds only when the Run Command's instance view reports `executionState` `Succeeded`
  and `exitCode` `0`.
