# Deploying DM Fitness

This runbook takes DM Fitness from an Azure subscription with a working `vm-shared` to a sign-in on
`https://dmfitness.dev`. After that, every merge to `main` deploys by itself, and
[step 12](#12-operation) covers day-to-day operation.

Do the steps in order. Each one needs only what an earlier step or a prerequisite provides.

Conventions:

- **Your machine** means PowerShell 7 (`pwsh`), in the root of this repository.
- **On the VM** means Windows PowerShell on `vm-shared`, opened with **Run as administrator**.
- A value in angle brackets, such as `<run-id>`, is a placeholder. Replace it, brackets included.
- This repository is public. Never put a secret, a subscription or tenant id, or an IP address in a
  file here.

## Contents

1. [What gets deployed](#1-what-gets-deployed)
2. [Prerequisites](#2-prerequisites)
3. [Check the shared VM](#3-check-the-shared-vm)
4. [Deploy the Azure resources](#4-deploy-the-azure-resources)
5. [Register DM Fitness in DM Auth](#5-register-dm-fitness-in-dm-auth)
6. [Store the client id and secret](#6-store-the-client-id-and-secret)
7. [Create the DNS records](#7-create-the-dns-records)
8. [Issue the certificates](#8-issue-the-certificates)
9. [Set up GitHub](#9-set-up-github)
10. [Run the first deployment](#10-run-the-first-deployment)
11. [Post-deploy checks](#11-post-deploy-checks)
12. [Operation](#12-operation)
13. [What sharing the VM means for trust](#13-what-sharing-the-vm-means-for-trust)
14. [What sign-out ends](#14-what-sign-out-ends)

## 1. What gets deployed

DM Fitness runs on `vm-shared`, the Windows VM that also runs DM Auth. The VM, its network and the
Log Analytics workspace `log-shared` belong to the
[DM Auth repository](https://github.com/dmarquez-dev/dm-auth). Nothing here changes them.

| Part | Address | IIS site and app pool | Folder on the VM |
|---|---|---|---|
| Client (SPA) | `https://dmfitness.dev` | `DMFitnessSpa` | `C:\inetpub\dmfitness\spa` |
| API | `https://api.dmfitness.dev` | `DMFitnessApi` | `C:\inetpub\dmfitness\api` |
| Database | `.\SQLEXPRESS`, local to the VM | | `DMFitness` is the database name |

`infra/dmfitness.bicep`, with the values in `infra/dmfitness.bicepparam`, creates:

- **In `rg-dmfitness`:** the Key Vault `kv-dmfitness` with the key `dataprotection`, Application
  Insights `appi-dmfitness`, the identity `id-dmfitness-github` that GitHub Actions signs in with, and
  the storage account `stdmfitnessdeploy`, whose container `deploy-packages` holds each deployment's
  files for 7 days.
- **In `rg-shared`:** the custom role `DM Fitness VM Run Command Operator` and the Run Command
  `bootstrap-dmfitness`, which sets up the sites, the API's settings and the database on the VM.

The workflow `CI/CD` (`.github/workflows/ci-cd.yml`) deploys the application. It creates two more Run
Commands on the VM, `deploy-dmfitness-api` and `deploy-dmfitness-spa`.

> **A push to `main` before step 9 is complete fails, and that is expected.** This includes the merge
> that brings the workflow in. The checks and package jobs pass, then `Deploy the API to vm-shared`
> and `Deploy the SPA to vm-shared` fail at `Sign in to Azure`. Nothing on the VM changes.

## 2. Prerequisites

On your machine:

- **PowerShell 7.** Check with `$PSVersionTable.PSVersion`.
- **Azure CLI** 2.72.0 or later, with Bicep. Sign in and select the subscription that holds
  `vm-shared`:

  ```powershell
  az login
  az account set --subscription <subscription-name-or-id>
  az bicep install
  az vm show --resource-group rg-shared --name vm-shared --query name --output tsv
  ```

  The last command prints `vm-shared`.

- **GitHub CLI**, signed in with `gh auth login` to an account that administers this repository.
- **An up-to-date `main`** of this repository.

Accounts and access:

- **An Azure role that can create role assignments** on the subscription: Owner, or Contributor
  together with User Access Administrator.
- **DM Auth running** on `vm-shared`, and an account you can sign in with at
  `https://auth.dmauth.dev`. That account will own the DM Fitness client registration.
- **The domain `dmfitness.dev`**, with its DNS at Cloudflare.
- **RDP access to `vm-shared`** as its administrator. The network accepts RDP only from the address
  set in DM Auth's shared deployment. If your address has changed, follow
  [DM Auth's runbook](https://github.com/dmarquez-dev/dm-auth/blob/main/docs/deployment.md), steps 3.3
  and 4.

Connect to the VM by its DNS name:

```powershell
$vmName = az network public-ip show --resource-group rg-shared --name pip-shared --query dnsSettings.fqdn --output tsv
mstsc /v:$vmName
```

## 3. Check the shared VM

### 3.1 The .NET runtime

Do this before the first deployment. On the VM:

```powershell
& "$env:ProgramFiles\dotnet\dotnet.exe" --list-runtimes
```

Look for `Microsoft.AspNetCore.App` and `Microsoft.NETCore.App`. Both must list `10.0.16` or a later
`10.0` version. Version 10.0.16 fixes
[GHSA-jhxf-6qff-p2jg](https://github.com/advisories/GHSA-jhxf-6qff-p2jg) (CVE-2026-128145), which lets
an anonymous request use up the CPU. DM Auth runs on the same runtime, so an old version affects it
too.

If the version is older, update the Hosting Bundle, which holds the runtime and IIS's ASP.NET Core
module.

> **This update restarts IIS, and so DM Auth too.** Every site on the VM is down for a moment. Pick a
> quiet time.

1. On the VM, download the **Hosting Bundle** for Windows from the
   [.NET 10 download page](https://dotnet.microsoft.com/download/dotnet/10.0), in the ASP.NET Core
   Runtime section, and run it.
2. Restart IIS so that it uses the new runtime:

   ```powershell
   net stop was /y
   net start w3svc
   ```

3. Run the `--list-runtimes` command again and see the new version.
4. Check DM Auth from your machine. This prints `200`:

   ```powershell
   curl.exe -s -o NUL -w "%{http_code}\n" https://api.auth.dmauth.dev/api/version
   ```

### 3.2 SQL Server Express

The bootstrap in step 4 needs SQL Server Express running, and does not start it. On the VM:

```powershell
Get-Service 'MSSQL$SQLEXPRESS'
```

`Status` must be `Running`. If it is not, start it:

```powershell
Start-Service 'MSSQL$SQLEXPRESS'
```

## 4. Deploy the Azure resources

### 4.1 Preview

On your machine:

```powershell
az deployment sub what-if --name dm-fitness --location westus2 --parameters infra/dmfitness.bicepparam
```

This changes nothing. On the first run, expect:

- `+ Create` for `rg-dmfitness` and everything in it.
- In `rg-shared`, `+ Create` for exactly two things: one role definition, and the Run Command
  `bootstrap-dmfitness`.
- `* Ignore` for everything else in `rg-shared`, such as `vm-shared` and DM Auth's Run Commands.
- Five `Unsupported` entries. They are the role assignments, whose names Azure cannot work out before
  the identity exists.

Stop if it lists a `Modify` or a `Delete` on the first run.

### 4.2 Deploy

```powershell
az deployment sub create --name dm-fitness --location westus2 --parameters infra/dmfitness.bicepparam
```

The command waits for `bootstrap-dmfitness` to finish, and fails if the script fails. See the outputs:

```powershell
az deployment sub show --name dm-fitness --query properties.outputs
```

They are `resourceGroupName`, `keyVaultName`, `keyVaultUri`, `dataProtectionKeyId`,
`githubIdentityClientId`, `deployStorageAccountName` and `deployContainerName`.

### 4.3 Read the result of `bootstrap-dmfitness`

```powershell
az vm run-command show --resource-group rg-shared --vm-name vm-shared --name bootstrap-dmfitness --instance-view --query "instanceView.{state:executionState, exitCode:exitCode, start:startTime, output:output, error:error}"
```

A good run has `state` `Succeeded`, `exitCode` `0`, and these lines in `output`, in this order. A line
that says what was created or removed can appear between them.

```text
[OK] log
[OK] prerequisites
[OK] parameters
[OK] app pools
[OK] API environment variables
[OK] sites
[OK] API HTTP to HTTPS redirect
[OK] SPA web.config
[OK] database
[OK] bootstrap-dmfitness
```

A failure writes one `[FAIL] <step>: <reason>` line and stops there. Fix the cause and run 4.2 again.
A second run is safe.

| Line | What to do |
|---|---|
| `[FAIL] log: C:\ProgramData\DMBootstrap does not exist; ...` | The shared host is not set up. Run DM Auth's shared deployment (its runbook, step 4). Never create the folder by hand: it would get the wrong permissions. |
| `[FAIL] prerequisites: missing ...` | The line names what is missing. For SQL Server Express that is not running, see step 3.2. For anything else, run DM Auth's shared deployment. |
| `[FAIL] parameters: ...` | A value in `infra/dmfitness.bicepparam` is not valid. Correct it in a pull request. |
| Any other step | Read the full log on the VM: `C:\ProgramData\DMBootstrap\bootstrap-dmfitness.log`. |

**Read files under `C:\ProgramData\DMBootstrap` only in PowerShell on the VM, with `Get-Content`.** Do
not open the folder in Explorer. If you choose **Continue** when it says that you do not have
permission, your account gets permanent access to the folder. DM Auth's next shared deployment then
fails, because the folder is no longer restricted.

**Check that `start` is later than the moment you began the deployment.** `start` is in UTC. To see it
in your own time, run this on your machine:

```powershell
([DateTimeOffset]'<start>').LocalDateTime
```

If it is not later, you are reading an earlier run. To make the script run again, delete the Run
Command, which changes nothing on the VM itself, and repeat 4.2:

```powershell
az vm run-command delete --resource-group rg-shared --vm-name vm-shared --name bootstrap-dmfitness --yes
```

Then open `https://auth.dmauth.dev` and sign in, to see that DM Auth still works.

## 5. Register DM Fitness in DM Auth

In a browser:

1. Sign in at `https://auth.dmauth.dev`. The client belongs to the account you use here, and only that
   account can change it later.
2. Open **Clients** and select **New client**.
3. Fill in the form:

   | Field | Value |
   |---|---|
   | Name | `DM Fitness`. Users see it when they allow access. |
   | Client type | **Confidential**. The form starts on Public. |
   | Redirect URIs | `https://api.dmfitness.dev/signin-oidc` |
   | Allowed scopes | `openid`, `profile`, `email` and `offline_access`. The form starts with `openid` only. |

4. Select **Register client**.

The dialog **Client registered** shows the **Client ID** and the **Client secret**. DM Auth shows the
secret only this once. Leave the dialog open, do step 6, and then select **Done**.

## 6. Store the client id and secret

The vault needs two secrets that the template does not create. On your machine, first give yourself
permission to write secrets. Being Owner is not enough.

```powershell
$vaultId = az keyvault show --name kv-dmfitness --query id --output tsv
$operatorId = az ad signed-in-user show --query id --output tsv
az role assignment create --assignee-object-id $operatorId --assignee-principal-type User --role "Key Vault Secrets Officer" --scope $vaultId
```

The permission can take up to 10 minutes to work.

Then run this block. It asks for each value in turn: copy it from the dialog of step 5 and paste it. The
value is not shown, and never reaches a command line or the shell history. It passes through a
temporary file, which the block deletes, even when a command fails. Do not close the window while the
block runs: the file could stay behind.

```powershell
& {
    $ErrorActionPreference = 'Stop'
    foreach ($secretName in 'Authentication--DmAuth--ClientId', 'Authentication--DmAuth--ClientSecret') {
        $secureValue = Read-Host -AsSecureString -Prompt $secretName
        $value = [System.Net.NetworkCredential]::new('', $secureValue).Password.Trim()
        if ($value -eq '') {
            throw "Nothing was entered for $secretName, so it was not stored."
        }

        $valueFile = Join-Path ([System.IO.Path]::GetTempPath()) "dmfitness-secret-$([System.IO.Path]::GetRandomFileName())"
        try {
            [System.IO.File]::WriteAllText($valueFile, $value)
            $value = $null
            az keyvault secret set --vault-name kv-dmfitness --name $secretName --file $valueFile --encoding utf-8 --output none
            if ($LASTEXITCODE -ne 0) {
                throw "az keyvault secret set exited with code $LASTEXITCODE for $secretName."
            }
        }
        finally {
            if (Test-Path -LiteralPath $valueFile) {
                Remove-Item -LiteralPath $valueFile -Force
            }
        }
    }
}
```

**If the window closed or PowerShell was stopped while the block ran**, the file can still be in your
temporary folder, with the value in plain text. Open PowerShell 7 and delete it. This removes only files
that the block made:

```powershell
Get-ChildItem -LiteralPath ([System.IO.Path]::GetTempPath()) -Filter 'dmfitness-secret-*' -File | Remove-Item -Force
```

Then run the block again.

If the block stops with `Forbidden`, wait a few minutes and run it again. Check the names, without
reading any value:

```powershell
az keyvault secret list --vault-name kv-dmfitness --query "[].name" --output tsv
```

It prints four names:

```text
Authentication--DmAuth--ClientId
Authentication--DmAuth--ClientSecret
AzureMonitor--ConnectionString
ConnectionStrings--FitnessDb
```

Clear the clipboard, and its history if you use it (Windows key + V, **Clear all**). You can then give
up the permission, in the same window:

```powershell
az role assignment delete --assignee-object-id $operatorId --role "Key Vault Secrets Officer" --scope $vaultId
```

## 7. Create the DNS records

Read the VM's public address on your machine. Do not write it in any file of this repository.

```powershell
az network public-ip show --resource-group rg-shared --name pip-shared --query ipAddress --output tsv
```

In the Cloudflare dashboard, open `dmfitness.dev`, then **DNS**, **Records**, and add two records:

| Type | Name | IPv4 address | Proxy status |
|---|---|---|---|
| A | `@` | the address you just read | **DNS only** |
| A | `api` | the address you just read | **DNS only** |

The proxy status must be **DNS only**, not **Proxied**. The VM has its own certificates, and the next
step needs Let's Encrypt to reach it directly. Add no AAAA record: the VM has no IPv6 address.

Check both names:

```powershell
$vmAddress = az network public-ip show --resource-group rg-shared --name pip-shared --query ipAddress --output tsv
foreach ($name in 'dmfitness.dev', 'api.dmfitness.dev') {
    "$name $((Resolve-DnsName -Name $name -Type A).IPAddress -eq $vmAddress)"
}
```

Both lines must end in `True`. If not, wait a few minutes and run it again.

## 8. Issue the certificates

[win-acme](https://www.win-acme.com/) gets a Let's Encrypt certificate for each site and renews it. DM
Auth's runbook installs it in `C:\Tools\win-acme`. If it is not there, download
`win-acme.v<version>.x64.pluggable.zip` from
[its GitHub releases](https://github.com/win-acme/win-acme/releases) and extract it to that folder.

On the VM, find the ids of the two sites:

```powershell
$appcmd = "$env:windir\System32\inetsrv\appcmd.exe"
$spaSiteId = & $appcmd list site DMFitnessSpa /text:id
$apiSiteId = & $appcmd list site DMFitnessApi /text:id
"SPA $spaSiteId, API $apiSiteId"
```

It prints two different numbers. In the same window, request the certificates:

```powershell
$wacs = 'C:\Tools\win-acme\wacs.exe'
$letsEncrypt = 'https://acme-v02.api.letsencrypt.org/'
& $wacs --baseuri $letsEncrypt --source iis --siteid $spaSiteId --host dmfitness.dev --installation iis --accepttos --emailaddress <your-email>
& $wacs --baseuri $letsEncrypt --source iis --siteid $apiSiteId --host api.dmfitness.dev --installation iis --accepttos --emailaddress <your-email>
```

- **`--baseuri` pins the certificate authority to Let's Encrypt.** Without it, a new installation of
  win-acme 2.4 uses ZeroSSL.
- Let's Encrypt checks each name over HTTP-01: it requests
  `http://<host>/.well-known/acme-challenge/<token>` on port 80. Both sites leave that path out of
  their redirect to HTTPS. Keep port 80 open, because renewals use it too.
- win-acme adds an HTTPS binding on port 443 to each site. The bootstrap never changes those bindings.

Check the bindings and the renewals:

```powershell
& $appcmd list site DMFitnessSpa
& $appcmd list site DMFitnessApi
& $wacs --baseuri $letsEncrypt --list
(Get-ScheduledTask -TaskName 'win-acme*').Actions.Arguments
```

Each site shows an `https/*:443:` binding with its host name. The list holds a renewal for each name. At
least one scheduled task names `acme-v02.api.letsencrypt.org`.

Then, on your machine:

```powershell
curl.exe -s -o NUL -w "%{http_code}\n" https://dmfitness.dev/
curl.exe -s -o NUL -w "%{http_code}\n" https://api.dmfitness.dev/
```

Any status except `000` means the certificate works. Nothing is deployed yet, so expect an error such
as `403` or `404`. `000` means that the connection or the certificate failed: run the line again without
`-s` to see why.

## 9. Set up GitHub

Until this step is complete, a push to `main` fails at the deploy jobs and changes nothing on the VM.
The merge that brought the workflow in has most likely failed that way already. Pull requests are not
affected: they run only `API checks` and `Client checks`, which read no secret.

### 9.1 The environment `production`

The Azure identity trusts any job that runs in the environment `production`. It does not check the
branch. The rule below is what keeps every other branch from deploying, so do not skip it.

1. On GitHub, open the repository's **Settings**, then **Environments**.
2. **If `production` is already listed, open it.** GitHub creates an environment when a job first names
   it, so a deploy job that ran before this setup has created it with no branch rule. **If it is not
   listed**, select **New environment**, enter `production` and select **Configure environment**.
3. Under **Deployment branches and tags**, choose **Selected branches and tags**.
4. Select **Add deployment branch or tag rule**, keep the type **Branch**, enter `main` and select
   **Add rule**. Remove any other rule.

Check it on your machine:

```powershell
gh api repos/dmarquez-dev/dm-fitness/environments/production --jq '.deployment_branch_policy'
gh api repos/dmarquez-dev/dm-fitness/environments/production/deployment-branch-policies --jq '.branch_policies[].name'
```

The first prints `{"custom_branch_policies":true,"protected_branches":false}`. The second prints `main`
and nothing else. If the first prints nothing or `null`, the environment has no rule yet.

**Optional: ask for an approval before each deploy.** On the same page you can turn on **Required
reviewers** and add yourself. Every deploy job then waits until you approve it. It is worth considering
because the GitHub identity can run any script on the VM ([step 13](#13-what-sharing-the-vm-means-for-trust)).
The cost is that a merge no longer deploys by itself. Leave **Prevent self-review** off if you are the
only reviewer.

### 9.2 The three secrets

They are secrets of the environment `production`, not of the repository. Each value goes straight from
Azure to GitHub, so none is shown:

```powershell
az deployment sub show --name dm-fitness --query properties.outputs.githubIdentityClientId.value --output tsv | gh secret set AZURE_CLIENT_ID --env production
az account show --query tenantId --output tsv | gh secret set AZURE_TENANT_ID --env production
az account show --query id --output tsv | gh secret set AZURE_SUBSCRIPTION_ID --env production
gh secret list --env production
```

The list shows `AZURE_CLIENT_ID`, `AZURE_SUBSCRIPTION_ID` and `AZURE_TENANT_ID`. The workflow uses no
other secret and no GitHub variable.

### 9.3 The ruleset `main`

`.github/rulesets/main.json` protects `main`. Every change needs a pull request, the checks `API checks`
and `Client checks` must pass, only merge commits are allowed, and the branch cannot be deleted or
force-pushed. Nobody can bypass it, and no approval is needed.

See whether it exists:

```powershell
gh api repos/dmarquez-dev/dm-fitness/rulesets --jq '.[] | {id, name, enforcement}'
```

If `main` is not listed, create it:

```powershell
gh api --method POST repos/dmarquez-dev/dm-fitness/rulesets --input .github/rulesets/main.json
```

If it is listed, update it with its `id`:

```powershell
gh api --method PUT repos/dmarquez-dev/dm-fitness/rulesets/<ruleset-id> --input .github/rulesets/main.json
```

Run the first command again. It shows `main` with `enforcement` `active`.

### 9.4 Settings to keep on

In **Settings**, **Advanced Security**, keep these on:

- **Secret scanning**, which looks for secrets in what is already pushed.
- **Push protection**, which refuses a push that holds a known kind of secret.

```powershell
gh api repos/dmarquez-dev/dm-fitness --jq '.security_and_analysis | {secret_scanning, secret_scanning_push_protection}'
```

Both must read `enabled`.

## 10. Run the first deployment

Check that step 3.1 is done. Then start the workflow by hand:

```powershell
gh workflow run ci-cd.yml --ref main
gh run list --workflow ci-cd.yml --branch main --event workflow_dispatch --limit 1
```

The list can take a few seconds to show the run. Take its id and follow it:

```powershell
gh run watch <run-id> --exit-status
```

All seven jobs must pass:

| Job | What it does |
|---|---|
| `API checks` | Builds the solution and runs its tests against SQL Server |
| `Client checks` | Lints, builds and tests the client |
| `Compute the version` | Works out the version, such as `0.1.<first-parent commit count>+<short sha>` |
| `Package the API` | Publishes the API, and builds and tests the migration bundle |
| `Deploy the API to vm-shared` | Applies the migrations, seeds the catalog and replaces the API's files |
| `Package the SPA` | Builds the client for the API address in `infra/dmfitness.bicepparam` |
| `Deploy the SPA to vm-shared` | Copies the client's files to its site |

The log of the step `Check the deploy script's outcome`, in each deploy job, shows what happened on the
VM. For the API it ends like this:

```text
[OK] parameters
[OK] startup
[OK] download (<sizes>)
[OK] verify
[OK] extract
[OK] package
[OK] migrations
[OK] api site
[OK] deploy-dmfitness
```

The SPA has `[OK] spa site` in place of `migrations` and `api site`. If a job fails, go to
[step 12.2](#122-read-a-failed-deploy).

## 11. Post-deploy checks

Run 11.1 to 11.3 on your machine.

### 11.1 Version and health

```powershell
curl.exe -s https://api.dmfitness.dev/api/version
curl.exe -s https://api.dmfitness.dev/health/ready
```

Expected:

```text
{"version":"0.1.<first-parent commit count>+<short sha>"}
{"status":"Healthy","checks":[{"name":"database","status":"Healthy"}]}
```

The version must equal the `Version:` line in the log of `Compute the version`. The first request after
a deploy can take several seconds.

### 11.2 Security headers

The client:

```powershell
curl.exe -s -o NUL -D - https://dmfitness.dev/
```

Expected: `200`, with these five headers among the others:

```text
Content-Security-Policy: default-src 'self'; script-src 'self'; style-src 'self'; img-src 'self' data:; font-src 'self'; connect-src 'self' https://api.dmfitness.dev; object-src 'none'; base-uri 'self'; frame-ancestors 'none'
Strict-Transport-Security: max-age=63072000; includeSubDomains
X-Frame-Options: DENY
X-Content-Type-Options: nosniff
Referrer-Policy: strict-origin-when-cross-origin
```

The API:

```powershell
curl.exe -s -o NUL -D - https://api.dmfitness.dev/api/version
```

Expected: `200`, with `Strict-Transport-Security: max-age=63072000; includeSubDomains`. That is the only
one of the five that the API sends. Do not use `curl.exe -I` here: it sends a `HEAD` request, which the
API answers with `401`.

### 11.3 Redirects and client routes

```powershell
curl.exe -s -o NUL -w "%{http_code} %{redirect_url}\n" "http://dmfitness.dev/a?x=1"
curl.exe -s -o NUL -w "%{http_code} %{redirect_url}\n" "http://api.dmfitness.dev/health/ready?x=1"
curl.exe -s -o NUL -w "%{http_code}\n" https://dmfitness.dev/exercises
curl.exe -s -o NUL -w "%{http_code}\n" https://dmfitness.dev/assets/missing.js
```

Expected:

```text
301 https://dmfitness.dev/a?x=1
301 https://api.dmfitness.dev/health/ready?x=1
200
404
```

### 11.4 Sign-in and the catalog

In a browser:

1. Open `https://dmfitness.dev`. The page **API health** shows `Healthy`, and the header shows **Sign
   in**.
2. Select **Sign in**. The browser goes to DM Auth. Sign in if it asks.
3. The first time, DM Auth shows **Authorize access** for DM Fitness. Select **Allow access**.
4. You are back on `https://dmfitness.dev`, and the header shows your name and **Sign out**.
5. Open `https://dmfitness.dev/account`. It shows your name and email.
6. Select **Exercises**. The count reads `876 exercises`.
7. Select **Sign out**. The header shows **Sign in** again.
8. Open `https://auth.dmauth.dev` and see that DM Auth still works.

If sign-in fails:

| What you see | Cause and fix |
|---|---|
| `HTTP Error 500.30` from the API | The API did not start, most often because a setting or a vault secret is missing. On the VM, open Event Viewer, **Windows Logs**, **Application**, and read the entries from `IIS AspNetCore Module V2`. The error names the setting. See steps 4.3 and 6. |
| `HTTP Error 500.30`, and the error says `AllowedReturnOrigins has an invalid entry at index 0` | `Cors__AllowedOrigins__0` ends in `/`, so the API does not start. The error names `AllowedReturnOrigins`, which the API sets from it, not the variable. Remove the trailing slash. See step 12.6. |
| `Bad Request` from the API on every address | The host name is not the one in `AllowedHosts`. Run step 4.2 again. |
| DM Auth refuses the request before you sign in | The client id or the redirect URI is wrong. Compare steps 5 and 6. |
| DM Auth accepts you, then you are back on DM Fitness, signed out, with no error page | Most often the client secret is wrong. Follow [step 12.7](#127-change-a-vault-secret). |
| Sign-in answers `500` at once | The API cannot use the key `dataprotection`. Run step 4.2 again, which restores the role. |

The API's errors are in Application Insights: in the Azure portal, open `appi-dmfitness`, **Logs**, and
run `exceptions | order by timestamp desc`. Entries can take a few minutes to arrive.

### 11.5 The database

This helper is used again in step 12. On the VM, paste it into the window:

```powershell
function Invoke-FitnessSql {
    param([string]$Query, [string]$Database = 'DMFitness')
    $connection = "Server=.\SQLEXPRESS;Database=$Database;Integrated Security=SSPI;TrustServerCertificate=True;Pooling=False"
    $adapter = New-Object System.Data.SqlClient.SqlDataAdapter $Query, $connection
    $adapter.SelectCommand.CommandTimeout = 600
    $table = New-Object System.Data.DataTable
    [void]$adapter.Fill($table)
    $table
}
```

Then, after the first sign-in:

```powershell
Invoke-FitnessSql 'SELECT COUNT(*) AS Exercises FROM dbo.Exercises'
Invoke-FitnessSql 'SELECT MigrationId FROM dbo.__EFMigrationsHistory ORDER BY MigrationId'
Invoke-FitnessSql "SELECT Id, CASE WHEN [Xml] LIKE '%AzureKeyVaultXmlDecryptor%' THEN 'encrypted' ELSE 'NOT ENCRYPTED' END AS Protection FROM dbo.DataProtectionKeys"
```

Expected: 876 exercises, one row for each migration in
`src/DMFitness.Infrastructure/Persistence/Migrations`, and at least one key, every one `encrypted`.
Those keys protect the session cookies. `NOT ENCRYPTED` means that the API ran without its Key Vault
key: run step 4.2 again.

## 12. Operation

### 12.1 Routine deploys

Merge a pull request into `main`. The workflow runs the checks, then packages and deploys the API and
the client separately, so one can fail while the other deploys. A running deploy is never cancelled. A
deploy that is still waiting for an earlier one can be replaced by a newer one.

To deploy `main` again without a change, use the commands of step 10.

The version is `<major.minor>.<first-parent commit count>+<short sha>`. `<major.minor>` is
`DmFitnessMajorMinorVersion` in `Directory.Build.props`. Change it in a pull request.

The first-parent commit count of the deployed commit counts only the commits made directly on `main`. A
merged pull request adds one, however many commits it holds, so a plain commit count is higher. Print
the first-parent count with the short sha from the version:

```powershell
git fetch origin
git rev-list --count --first-parent <short sha>
```

### 12.2 Read a failed deploy

1. Open the failed run on GitHub, or print the log of its failed steps:

   ```powershell
   gh run view <run-id> --log-failed
   ```

2. Find the step that failed:

   | Step | What to check |
   |---|---|
   | `Test the migration bundle` (`Package the API`) | The migrations or the seed do not work on an empty database. Fix them in a pull request. Nothing was deployed. |
   | `Download the package` | The package is kept for one day. Start a new run (step 10) rather than re-running only the failed jobs. |
   | `Sign in to Azure` | The environment or its secrets: steps 9.1 and 9.2. |
   | `Upload the package and the migration bundle to staging storage` (API), `Upload the package to staging storage` (client) or `Run the deploy script on vm-shared` | A role is missing, or is less than 10 minutes old. Wait and run again, or run step 4.2. |
   | `Check the deploy script's outcome` | The script failed on the VM. Read its `[FAIL]` line. |

   **If `Run the deploy script on vm-shared` failed, do not trust the output printed by the step after
   it.** The Run Command was not created, so that step can show the previous deploy, even a successful
   one.

3. Read the script's result again at any time. For the client, use `deploy-dmfitness-spa`:

   ```powershell
   az vm run-command show --resource-group rg-shared --vm-name vm-shared --name deploy-dmfitness-api --instance-view --query "instanceView.{state:executionState, exitCode:exitCode, start:startTime, output:output, error:error}"
   ```

   `start` tells you which deploy you are looking at. It is in UTC: step 4.3 has the command that shows
   it in your own time.

4. Find the `[FAIL] <step>: <reason>` line:

   | Step | Meaning |
   |---|---|
   | `parameters` | The workflow passed a wrong value. Nothing was touched. |
   | `startup` | `C:\ProgramData\DMBootstrap` is missing. See step 4.3. |
   | `download` | The VM's identity could not read the package. A role is missing or very new. |
   | `verify`, `extract`, `package` | The package is damaged or incomplete. Start a new run. |
   | `migrations` | See [step 12.3](#123-a-failed-migration). |
   | `api site` | The app pool did not stop or start, or the copy failed. See [step 12.4](#124-start-the-api-pool-by-hand). |
   | `spa site` | The copy failed, or the site has no `web.config`. If it has none, run step 4.2. |

   No pool and no site folder is touched before `package` has passed, so after an earlier failure the
   previous release is still running.

The files of the last deploy stay on the VM, in `C:\ProgramData\DMBootstrap\deploy-dmfitness\api` and
`...\spa`, until the next one. `robocopy.log` there is the log of the copy. Read it in
PowerShell, never through Explorer, for the reason in step 4.3. Do not touch
`C:\ProgramData\DMBootstrap\deploy`, which is DM Auth's.

### 12.3 A failed migration

An API deploy stops the pool, runs the migrations, and only then replaces the files. When a migration
fails:

- The job is red, and the reason starts with `the migration bundle exited with code` or says that the
  bundle did not finish within its budget of 300 seconds.
- **The old API files are still in place.** The script starts the pool again, so the old version runs.
- **Migrations that finished before the failing one stay applied.** The old code now runs on a partly
  newer database.
- The client may have deployed. It does not wait for the API.

What to do:

1. See how far it got with the second query of step 11.5.
2. Read the full output on the VM, in PowerShell and never through Explorer (step 4.3 says why):

   ```powershell
   Get-Content C:\ProgramData\DMBootstrap\deploy-dmfitness\api\bundle-stdout.log
   Get-Content C:\ProgramData\DMBootstrap\deploy-dmfitness\api\bundle-stderr.log
   ```

3. If the failing migration is not in that history table, correct it in a pull request. The merge
   deploys it. Never edit a migration that production has applied: add a new one.
4. If the cause was outside the migration, such as a full disk, fix it and start a new run.

### 12.4 Start the API pool by hand

The API stays down, and you must start its pool, in two cases:

- The `[FAIL]` line ends with `starting app pool DMFitnessApi again also failed`.
- The Run Command was cut off after the pool had stopped, because it passed its limit of 900 seconds.
  Then there is no `[FAIL]` line, and `state` in step 12.2 is not `Succeeded`.

On the VM:

```powershell
$appcmd = "$env:windir\System32\inetsrv\appcmd.exe"
& $appcmd list apppool DMFitnessApi
& $appcmd start apppool /apppool.name:DMFitnessApi
```

The first command shows `state:Started` or `state:Stopped`. Then run the checks of step 11.1 and start
a new run. The deploy may have stopped halfway through the copy, so do not leave it there.

### 12.5 Go back to an earlier version

**Usual way: revert in a pull request.** It goes through the checks and deploys like any merge.

```powershell
git switch main
git pull
git switch --create revert/<topic>
git revert --no-edit --mainline 1 <merge-commit>
git push --set-upstream origin revert/<topic>
gh pr create --base main --title "revert: <what is undone>" --body "<why>"
```

Merge it with a merge commit when its checks pass.

**If that merge added a migration, do not revert it.** Going back never undoes a migration. The
reverted code would lose the migration's file while the database keeps its change. Write a pull request
that restores the old behaviour and, if the schema has to change, adds a new migration.

**Quick way: re-run an older run of `main`.** Open it on GitHub and select **Re-run all jobs**. GitHub
allows this for 30 days. It deploys that run's older code, with these limits:

- **The database stays as it is.** Older code then runs on a newer schema. Do this only if that code
  works with it.
- `main` still holds the newer code, so the next merge deploys it again. Follow up with a pull request.

For the same reason, do not re-run an old run of `main` just to retry it. Start a new one (step 10).

### 12.6 The API's settings, and running the bootstrap again

The API's settings that are not secret are environment variables of the app pool `DMFitnessApi`:

| Variable | Value |
|---|---|
| `KeyVault__Uri` | The output `keyVaultUri` |
| `KeyVault__DataProtectionKeyId` | The output `dataProtectionKeyId` |
| `Authentication__DmAuth__Authority` | `dmAuthAuthority` in `infra/dmfitness.bicepparam` |
| `Cors__AllowedOrigins__0` | `https://` and `spaHostName`, with no trailing slash |
| `AllowedHosts` | `apiHostName` |

**Each bootstrap resets these five variables and removes any other variable on that pool.** To keep a new
variable, add it to `infra/scripts/bootstrap-dmfitness.ps1` in a pull request. A normal deploy never
changes them. See them on the VM:

```powershell
& "$env:windir\System32\inetsrv\appcmd.exe" list apppool DMFitnessApi /config
```

A merge does not deploy `infra/`, except for the deploy script. After a change to the Bicep files, the
bootstrap script or `infra/iis/dmfitness-spa.web.config`, run step 4 again from an up-to-date `main`.
It rewrites the client's `web.config`, and keeps the HTTPS bindings and the data.

### 12.7 Change a vault secret

The API reads the vault when it starts, so a new value needs a restart of the pool.

| Secret | How to change it |
|---|---|
| `Authentication--DmAuth--ClientId`, `Authentication--DmAuth--ClientSecret` | DM Auth cannot show or replace the secret of an existing client. Register a new client (step 5) and store both values (step 6). |
| `ConnectionStrings--FitnessDb`, `AzureMonitor--ConnectionString` | The template writes them. Change the template in a pull request and run step 4 again, which replaces a value set by hand. |

Then restart the pool, on the VM:

```powershell
& "$env:windir\System32\inetsrv\appcmd.exe" recycle apppool /apppool.name:DMFitnessApi
```

Repeat the sign-in check of step 11.4. When it works, delete the old client. In DM Auth, open it and go
to **Danger zone**. Select **Deactivate client**, then **Delete permanently**, and confirm with
**Delete**. DM Auth deletes only an inactive client. Users then have to sign in again.

**Never delete the key `dataprotection` or purge the vault.** The vault has soft delete, so something
deleted can be recovered for 90 days. It has no purge protection, so a purge is final. Without that key,
the stored Data Protection keys cannot be read and every session is lost.

### 12.8 Change a host name

Sign-in does not work between items 3 and 5. The example changes the API's host name.

1. Add an A record for the new name, as in step 7.
2. In DM Auth, open the client, select **Add redirect URI**, enter
   `https://<new-api-host>/signin-oidc` and select **Save changes**. Keep the old one for now. A new
   client host name needs no change in DM Auth.
3. Change `apiHostName` or `spaHostName` in `infra/dmfitness.bicepparam` in a pull request, and merge
   it. Keep the form `param apiHostName = '<host>'` on one line, because the workflow reads it to build
   the client.
4. Update your `main` and run step 4 again.
5. Issue a certificate for the new name, as in step 8.
6. Do the checks of step 11 with the new name.

**The old bindings stay**, because the bootstrap never removes one. Remove them on the VM, with the site
`DMFitnessApi` or `DMFitnessSpa`:

```powershell
$appcmd = "$env:windir\System32\inetsrv\appcmd.exe"
& $appcmd set site /site.name:DMFitnessApi "/-bindings.[protocol='http',bindingInformation='*:80:<old-host>']"
& $appcmd set site /site.name:DMFitnessApi "/-bindings.[protocol='https',bindingInformation='*:443:<old-host>']"
& $appcmd list site DMFitnessApi
```

Then cancel the old renewal, using the id that `--list` shows:

```powershell
$wacs = 'C:\Tools\win-acme\wacs.exe'
$letsEncrypt = 'https://acme-v02.api.letsencrypt.org/'
& $wacs --baseuri $letsEncrypt --list
& $wacs --baseuri $letsEncrypt --cancel --id <renewal-id>
```

Last, remove the old A record and the old redirect URI.

### 12.9 Back up the database

**Nothing backs up `DMFitness` for you.** SQL Server Express cannot schedule backups by itself. Make one
before any deploy with a risky migration, and regularly once there is real data.

On the VM, with the helper of step 11.5 in the window:

```powershell
$folder = (Invoke-FitnessSql "SELECT CAST(SERVERPROPERTY('InstanceDefaultBackupPath') AS nvarchar(400)) AS Folder").Folder
$backup = Join-Path $folder "DMFitness-$(Get-Date -Format yyyyMMdd-HHmmss).bak"
Invoke-FitnessSql "BACKUP DATABASE [DMFitness] TO DISK = N'$backup' WITH CHECKSUM"
Invoke-FitnessSql "RESTORE VERIFYONLY FROM DISK = N'$backup' WITH CHECKSUM"
Get-Item $backup
```

It prints the new file and no error. Copy the file off the VM: a backup on the same disk is lost with
it. To run this every day, use Windows Task Scheduler, as in
[Schedule and automate backups of SQL Server Express databases](https://learn.microsoft.com/troubleshoot/sql/database-engine/backup-restore/schedule-automate-backup-database).

To restore, which **replaces everything in the database**:

```powershell
$appcmd = "$env:windir\System32\inetsrv\appcmd.exe"
& $appcmd stop apppool /apppool.name:DMFitnessApi
Invoke-FitnessSql -Database master "RESTORE DATABASE [DMFitness] FROM DISK = N'<backup-file>' WITH REPLACE, CHECKSUM"
& $appcmd start apppool /apppool.name:DMFitnessApi
```

If it says that the database is in use, wait a few seconds for the pool to stop and run the `RESTORE`
line again. Start the pool even if the restore fails. Then do the checks of step 11.

### 12.10 Patching

| What | How |
|---|---|
| Windows | Updates install automatically. DM Auth's shared template sets that. |
| .NET runtime and ASP.NET Core module | By hand, as in step 3.1. The API and the migration bundle use the VM's runtime, so nothing has to be deployed again. |
| SQL Server Express, win-acme | By hand, on the VM. Both are shared with DM Auth. |
| GitHub Actions versions | Dependabot opens a pull request, weekly at most. |
| NuGet and npm packages | By hand, in a pull request. Dependabot does not watch them here. |

Restarting the VM, IIS or SQL Server Express also stops DM Auth. Check both applications afterwards.

## 13. What sharing the VM means for trust

DM Auth and DM Fitness are not isolated from each other. Treat the VM as one trust zone.

- **The GitHub identity of either application can run any script as LocalSystem on `vm-shared`.** Azure
  lets the identity write Run Commands on the VM, and whoever writes a Run Command chooses its script.
  Someone who can deploy DM Fitness can therefore read or change DM Auth, and the other way round.
- **Any process on the VM can use the VM's identity, and that identity reads the vaults of both
  applications.** A flaw that lets an attacker run code in the DM Fitness API also exposes DM Auth's
  secrets, including the key that signs its tokens.

What limits this today:

- Only a job in the environment `production` can sign in to Azure, and only `main` can use that
  environment (step 9.1).
- `main` changes only through a pull request that passes the checks (step 9.3).
- A pull request runs no deploy job and reads no secret.

So protect every account that can merge here or in DM Auth's repository as you would the VM's
administrator account. Required reviewers (step 9.1) add one more barrier. Separate VMs would remove the
problem, at the cost of a second VM.

## 14. What sign-out ends

**Sign out** ends the DM Fitness session: the cookie is deleted, and the browser has to sign in again.
The API then asks DM Auth to revoke the refresh token, and sends DM Fitness's client id and secret with
the request, which DM Auth requires. If the revocation fails, the API logs a warning that starts with
`DM Auth token revocation`, and the sign-out still succeeds.

Sign-out works while DM Auth is down too. If the API needed fresh tokens from DM Auth and could not
get them, because DM Auth was unreachable, timed out, or answered with an unexpected status
or a body the API could not read, the sign-out still succeeds and the cookie is still deleted. The API
still asks DM Auth to revoke the refresh token the cookie holds, and the sign-out succeeds whether or
not that revocation gets through.

Signing out of DM Fitness does not sign you out of DM Auth. The next **Sign in** can therefore succeed
without asking for your password.
