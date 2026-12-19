<!-- frozen: 20261218-2221-azure-deployment, Gate 2 -->

# Azure resources, VM names and API settings

Names only. Implementers copy the values, never a pointer to this file.

## Template

`infra/dmfitness.bicep`, subscription scope, with modules `infra/modules/dmfitness-*.bicep`.
Deployment name `dm-fitness`, location `westus2`.

Parameters with a literal in `infra/dmfitness.bicepparam`, one per line:

| Parameter | Value |
|---|---|
| `spaHostName` | `dmfitness.dev` |
| `apiHostName` | `api.dmfitness.dev` |
| `dmAuthAuthority` | `https://api.auth.dmauth.dev` |

The line `param apiHostName = '<host>'` is machine-read (`pipeline.md`, `api-origin.mjs`): it stays on
one line, single-quoted, with nothing after it.

Every other parameter has a default in the template.

| Resource | Name |
|---|---|
| Resource group | `rg-dmfitness` |
| Key Vault | `kv-dmfitness` |
| Data Protection key (RSA 2048, `wrapKey` and `unwrapKey`) | `dataprotection` |
| Application Insights, on the existing workspace `log-shared` | `appi-dmfitness` |
| GitHub OIDC user-assigned identity | `id-dmfitness-github` |
| Federated credential | `github-main`, subject `repo:dmarquez-dev/dm-fitness:environment:production` |
| Staging storage account | `stdmfitnessdeploy` |
| Staging container | `deploy-packages` |
| Custom role, defined in and assignable to `rg-shared` only | `DM Fitness VM Run Command Operator` |
| Existing, referenced and never declared | `rg-shared`, `vm-shared`, `log-shared` |

A staged blob is deleted 7 days after it was written.

Outputs (all `string`): `resourceGroupName`, `keyVaultName`, `keyVaultUri`, `dataProtectionKeyId`
(versionless), `githubIdentityClientId`, `deployStorageAccountName`, `deployContainerName`.

## Grants, complete

| Principal | Role | Scope |
|---|---|---|
| `id-dmfitness-github` | Storage Blob Data Contributor | container `deploy-packages` |
| `id-dmfitness-github` | `DM Fitness VM Run Command Operator` (`virtualMachines/read`, `virtualMachines/runCommands/read`, `virtualMachines/runCommands/write`) | `vm-shared` |
| `vm-shared` system-assigned identity | Storage Blob Data Reader | container `deploy-packages` |
| `vm-shared` system-assigned identity | Key Vault Secrets User | `kv-dmfitness` |
| `vm-shared` system-assigned identity | Key Vault Crypto Service Encryption User | key `dataprotection` |

## Run Commands on `vm-shared`

| Name | Created by | Script |
|---|---|---|
| `bootstrap-dmfitness` | the template | `infra/scripts/bootstrap-dmfitness.ps1` |
| `deploy-dmfitness-api` | the workflow | `infra/scripts/deploy-dmfitness.ps1` |
| `deploy-dmfitness-spa` | the workflow | `infra/scripts/deploy-dmfitness.ps1` |

## On the VM

| Thing | Value |
|---|---|
| App pools and sites | `DMFitnessApi`, `DMFitnessSpa` |
| Site folders | `C:\inetpub\dmfitness\api`, `C:\inetpub\dmfitness\spa` |
| Database, on `.\SQLEXPRESS` | `DMFitness` |
| Login and database user | `IIS APPPOOL\DMFitnessApi` |
| Folder that must already exist, and that no DM Fitness script creates | `C:\ProgramData\DMBootstrap` |
| Bootstrap transcript | `C:\ProgramData\DMBootstrap\bootstrap-dmfitness.log` |
| Staging folders | `C:\ProgramData\DMBootstrap\deploy-dmfitness\api` and `...\spa` |

`C:\ProgramData\DMBootstrap\deploy\` belongs to DM Auth's deploy script, which deletes and recreates
its own subfolders there.

Guarantee to the deploy script: after `bootstrap-dmfitness` succeeds, both pools, both sites, both
site folders, the database and the SPA's `web.config` exist.

## The API's production settings, complete

| Configuration key | Source | Name there | Value |
|---|---|---|---|
| `KeyVault:Required` | committed `appsettings.json` | | `true` |
| `KeyVault:Uri` | pool variable | `KeyVault__Uri` | output `keyVaultUri` |
| `KeyVault:DataProtectionKeyId` | pool variable | `KeyVault__DataProtectionKeyId` | output `dataProtectionKeyId` |
| `Authentication:DmAuth:Authority` | pool variable | `Authentication__DmAuth__Authority` | `dmAuthAuthority` |
| `Cors:AllowedOrigins:0` | pool variable | `Cors__AllowedOrigins__0` | `https://<spaHostName>` |
| `AllowedHosts` | pool variable | `AllowedHosts` | `<apiHostName>` |
| `ConnectionStrings:FitnessDb` | vault secret, created by the template | `ConnectionStrings--FitnessDb` | `Server=.\SQLEXPRESS;Database=DMFitness;Trusted_Connection=True;TrustServerCertificate=True` |
| `AzureMonitor:ConnectionString` | vault secret, created by the template | `AzureMonitor--ConnectionString` | connection string of `appi-dmfitness` |
| `Authentication:DmAuth:ClientId` | vault secret, seeded by the user | `Authentication--DmAuth--ClientId` | from DM Auth's client registration |
| `Authentication:DmAuth:ClientSecret` | vault secret, seeded by the user | `Authentication--DmAuth--ClientSecret` | from DM Auth's client registration |
| `OpenApi:Enabled` | committed `appsettings.json` | | `false` |

The pool carries exactly the five variables above. `ASPNETCORE_ENVIRONMENT` is not set, so the API runs
as Production. A change to a vault secret takes effect when the pool restarts.

### `KeyVault:DataProtectionKeyId`, read by the API at startup

| Value | `KeyVault:Required` | Result |
|---|---|---|
| absolute `https` URI | either | keys protected with that Key Vault key |
| missing, empty or whitespace | `true` | startup throws `InvalidOperationException` naming the key |
| missing, empty or whitespace | `false` | keys stored without Key Vault protection |
| anything else | either | startup throws `InvalidOperationException` naming the key |

## SPA response headers

Set by `infra/iis/dmfitness-spa.web.config`, in which `__API_ORIGIN__` stands for
`https://<apiHostName>` until the bootstrap writes the file.

| Header | Value |
|---|---|
| `Content-Security-Policy` | `default-src 'self'; script-src 'self'; style-src 'self'; img-src 'self' data:; font-src 'self'; connect-src 'self' __API_ORIGIN__; object-src 'none'; base-uri 'self'; frame-ancestors 'none'` |
| `Strict-Transport-Security` | `max-age=63072000; includeSubDomains` |
| `X-Frame-Options` | `DENY` |
| `X-Content-Type-Options` | `nosniff` |
| `Referrer-Policy` | `strict-origin-when-cross-origin` |

The API sends the same `Strict-Transport-Security` value on HTTPS responses outside Development, except
on a 500 written by the exception handler.
