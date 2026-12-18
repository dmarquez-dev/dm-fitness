<#
.SYNOPSIS
	Configures the DM Fitness IIS sites, app pools, API settings, SPA web.config and database on the
	shared VM.

.DESCRIPTION
	Delivered by the bootstrap-dmfitness managed Run Command (infra/modules/dmfitness-bootstrap.bicep)
	and run under Windows PowerShell 5.1 as LocalSystem, on a VM where the dm-auth repository's
	bootstrap-host.ps1 has installed IIS, IIS URL Rewrite, the ASP.NET Core Hosting Bundle and SQL
	Server Express. No parameter carries a secret.

	DM Auth runs on the same VM. This script changes only pools, sites, folders, a database, a login
	and a rewrite rule of DM Fitness's own, and it starts or stops no service of the host.

	Idempotent: a re-run with the same parameters leaves the same state. It rewrites the SPA web.config
	and resets the API pool's environment variables to the values passed. It never creates or removes an
	https binding: the certificate tool owns those.

	Protocol: each completed step writes "[OK] <step>"; a failure writes "[FAIL] <step>: <reason>" and
	exits 1. The transcript is C:\ProgramData\DMBootstrap\bootstrap-dmfitness.log. When that folder does
	not exist the script fails at step "log" and changes nothing: bootstrap-host.ps1 creates it, with
	access for SYSTEM and Administrators only.
	This file is ASCII only: Windows PowerShell 5.1 misreads non-ASCII text in a BOM-less script.

.PARAMETER ApiHostName
	Host name of the API site, e.g. api.fitness.example.com.

.PARAMETER SpaHostName
	Host name of the SPA site, e.g. fitness.example.com.

.PARAMETER KeyVaultUri
	URI of the DM Fitness Key Vault (the keyVaultUri output of infra/dmfitness.bicep).

.PARAMETER DataProtectionKeyId
	Versionless identifier of the Data Protection key (the dataProtectionKeyId output).

.PARAMETER DmAuthAuthority
	Base URL of the DM Auth server the API signs users in against.

.PARAMETER SpaWebConfigBase64
	Base64 of infra/iis/dmfitness-spa.web.config, the SPA web.config template.
#>
[CmdletBinding()]
param(
	[Parameter(Mandatory = $true)]
	[AllowEmptyString()]
	[string]$ApiHostName,

	[Parameter(Mandatory = $true)]
	[AllowEmptyString()]
	[string]$SpaHostName,

	[Parameter(Mandatory = $true)]
	[AllowEmptyString()]
	[string]$KeyVaultUri,

	[Parameter(Mandatory = $true)]
	[AllowEmptyString()]
	[string]$DataProtectionKeyId,

	[Parameter(Mandatory = $true)]
	[AllowEmptyString()]
	[string]$DmAuthAuthority,

	[Parameter(Mandatory = $true)]
	[AllowEmptyString()]
	[string]$SpaWebConfigBase64
)

$ErrorActionPreference = 'Stop'

$LogDirectory = 'C:\ProgramData\DMBootstrap'
$LogPath = Join-Path $LogDirectory 'bootstrap-dmfitness.log'
$InetsrvPath = Join-Path $env:SystemRoot 'System32\inetsrv'
$WebAdministrationPath = Join-Path $InetsrvPath 'Microsoft.Web.Administration.dll'
$RewriteModulePath = Join-Path $InetsrvPath 'rewrite.dll'
$SqlServiceName = 'MSSQL$SQLEXPRESS'
$SqlConnectionString = 'Server=.\SQLEXPRESS;Database=master;Integrated Security=SSPI;TrustServerCertificate=True;Connect Timeout=60'
$DatabaseName = 'DMFitness'
$ApiPoolName = 'DMFitnessApi'
$SpaPoolName = 'DMFitnessSpa'
$ApiSiteName = 'DMFitnessApi'
$SpaSiteName = 'DMFitnessSpa'
$ApiSitePath = 'C:\inetpub\dmfitness\api'
$SpaSitePath = 'C:\inetpub\dmfitness\spa'
$RedirectRuleName = 'DMFitness HTTP to HTTPS'
$ApiOriginToken = '__API_ORIGIN__'
$Utf8NoBom = New-Object System.Text.UTF8Encoding($false)
$script:TranscriptStarted = $false

function Write-StepOk {
	param([string]$Step)

	Write-Host "[OK] $Step"
}

function Stop-WithFailure {
	param(
		[string]$Step,
		[string]$Reason
	)

	$singleLineReason = ($Reason -replace '[\r\n]+', ' ').Trim()
	Write-Host "[FAIL] ${Step}: $singleLineReason"
	if ($script:TranscriptStarted) {
		try {
			Stop-Transcript | Out-Null
		}
		catch {
			# The failure is already written; a transcript that cannot close must not mask it.
			Write-Host "transcript could not be stopped: $($_.Exception.Message)"
		}
	}
	exit 1
}

function Invoke-Step {
	param(
		[string]$Step,
		[scriptblock]$Action
	)

	try {
		& $Action | Out-Null
	}
	catch {
		Stop-WithFailure -Step $Step -Reason $_.Exception.Message
	}
	Write-StepOk -Step $Step
}

function New-ServerManager {
	return New-Object Microsoft.Web.Administration.ServerManager
}

# Returns the SPA web.config: the decoded template with the API's origin filled in. Throws when the
# template is not base64, has no placeholder, or does not give well-formed XML.
function Get-SpaWebConfigContent {
	param(
		[string]$TemplateBase64,
		[string]$ApiOrigin
	)

	$template = $Utf8NoBom.GetString([System.Convert]::FromBase64String($TemplateBase64))
	if ($template.Length -gt 0 -and $template[0] -eq [char]0xFEFF) {
		$template = $template.Substring(1)
	}
	if (-not $template.Contains($ApiOriginToken)) {
		throw "the SPA web.config template does not contain $ApiOriginToken"
	}
	$content = $template.Replace($ApiOriginToken, $ApiOrigin)
	$parsed = New-Object System.Xml.XmlDocument
	$parsed.LoadXml($content)
	return $content
}

# Serializes the attributes of a rewrite rule that this script sets, so an existing rule can be
# compared with the desired one through the same configuration API on both sides.
function Get-RewriteRuleSignature {
	param($Rule)

	$parts = New-Object System.Collections.Generic.List[string]
	$parts.Add([string]$Rule['name'])
	$parts.Add([string]$Rule['stopProcessing'])
	$parts.Add([string]$Rule.GetChildElement('match')['url'])
	$conditions = $Rule.GetChildElement('conditions')
	$parts.Add([string]$conditions['logicalGrouping'])
	foreach ($condition in $conditions.GetCollection()) {
		foreach ($attributeName in @('input', 'pattern', 'negate', 'ignoreCase')) {
			$parts.Add([string]$condition[$attributeName])
		}
	}
	$action = $Rule.GetChildElement('action')
	foreach ($attributeName in @('type', 'url', 'redirectType', 'appendQueryString')) {
		$parts.Add([string]$action[$attributeName])
	}
	return ($parts -join '|')
}

# Builds, without adding it, the API site's http to https rule: a permanent redirect to the same
# host and path over https, except paths under /.well-known/acme-challenge/.
function New-RedirectRule {
	param($Rules)

	$rule = $Rules.CreateElement('rule')
	$rule['name'] = $RedirectRuleName
	$rule['stopProcessing'] = $true
	$rule.GetChildElement('match')['url'] = '(.*)'
	$conditions = $rule.GetChildElement('conditions')
	$conditions['logicalGrouping'] = 'MatchAll'
	$conditionCollection = $conditions.GetCollection()
	$httpsCondition = $conditionCollection.CreateElement('add')
	$httpsCondition['input'] = '{HTTPS}'
	$httpsCondition['pattern'] = 'off'
	$httpsCondition['ignoreCase'] = $true
	[void]$conditionCollection.Add($httpsCondition)
	$acmeCondition = $conditionCollection.CreateElement('add')
	$acmeCondition['input'] = '{REQUEST_URI}'
	$acmeCondition['pattern'] = '^/\.well-known/acme-challenge/'
	$acmeCondition['negate'] = $true
	[void]$conditionCollection.Add($acmeCondition)
	$action = $rule.GetChildElement('action')
	$action['type'] = 'Redirect'
	$action['url'] = 'https://{HTTP_HOST}{REQUEST_URI}'
	$action['redirectType'] = 'Permanent'
	$action['appendQueryString'] = $false
	return $rule
}

function Invoke-SqlBatch {
	param(
		[System.Data.SqlClient.SqlConnection]$Connection,
		[string]$Sql
	)

	$command = $Connection.CreateCommand()
	try {
		$command.CommandText = $Sql
		$command.CommandTimeout = 120
		[void]$command.ExecuteNonQuery()
	}
	finally {
		$command.Dispose()
	}
}

# Any terminating error that escapes a step's own handling still ends in one [FAIL] line and exit 1.
trap {
	Stop-WithFailure -Step 'bootstrap-dmfitness' -Reason $_.Exception.Message
}

# The folder is never created here: one created by this script would inherit C:\ProgramData's
# permissions instead of the restricted ones bootstrap-host.ps1 gives it.
if (-not (Test-Path -LiteralPath $LogDirectory -PathType Container)) {
	Stop-WithFailure -Step 'log' -Reason "$LogDirectory does not exist; deploy the shared host (bootstrap-host) first"
}
try {
	Start-Transcript -Path $LogPath -Append | Out-Null
	$script:TranscriptStarted = $true
}
catch {
	Stop-WithFailure -Step 'log' -Reason $_.Exception.Message
}
Write-StepOk -Step 'log'

# SQL Server must already be running: its service belongs to the host, so this script does not start it.
Invoke-Step -Step 'prerequisites' -Action {
	$missing = New-Object System.Collections.Generic.List[string]
	if ($null -eq (Get-Service -Name 'W3SVC' -ErrorAction SilentlyContinue) -or -not (Test-Path -LiteralPath $WebAdministrationPath)) {
		$missing.Add("IIS (W3SVC service and $WebAdministrationPath)")
	}
	else {
		Add-Type -Path $WebAdministrationPath
		$manager = New-ServerManager
		try {
			$globalModules = $manager.GetApplicationHostConfiguration().GetSection('system.webServer/globalModules').GetCollection()
			if (@($globalModules | Where-Object { $_['name'] -eq 'AspNetCoreModuleV2' }).Count -eq 0) {
				$missing.Add('ASP.NET Core Module V2 (AspNetCoreModuleV2 in system.webServer/globalModules)')
			}
		}
		finally {
			$manager.Dispose()
		}
	}
	if (-not (Test-Path -LiteralPath $RewriteModulePath)) {
		$missing.Add("IIS URL Rewrite ($RewriteModulePath)")
	}
	$sqlService = Get-Service -Name $SqlServiceName -ErrorAction SilentlyContinue
	if ($null -eq $sqlService) {
		$missing.Add("SQL Server Express (service $SqlServiceName)")
	}
	elseif ($sqlService.Status -ne 'Running') {
		$missing.Add("a running SQL Server Express (service $SqlServiceName is $($sqlService.Status))")
	}
	if ($missing.Count -gt 0) {
		throw ('missing ' + ($missing -join '; '))
	}
}

# Everything a later step needs from the parameters is checked here, before IIS or SQL Server
# changes. A refused value is named, not echoed.
Invoke-Step -Step 'parameters' -Action {
	$hostNames = [ordered]@{ ApiHostName = $ApiHostName; SpaHostName = $SpaHostName }
	foreach ($name in $hostNames.Keys) {
		if ($hostNames[$name] -notmatch '\A(?=.{1,253}\z)[A-Za-z0-9]([A-Za-z0-9-]{0,61}[A-Za-z0-9])?(\.[A-Za-z0-9]([A-Za-z0-9-]{0,61}[A-Za-z0-9])?)*\z') {
			throw "$name is not a valid host name"
		}
	}
	if ($ApiHostName -eq $SpaHostName) {
		throw 'ApiHostName and SpaHostName are the same'
	}
	$uris = [ordered]@{ KeyVaultUri = $KeyVaultUri; DataProtectionKeyId = $DataProtectionKeyId; DmAuthAuthority = $DmAuthAuthority }
	foreach ($name in $uris.Keys) {
		$parsedUri = $null
		if (-not [System.Uri]::TryCreate($uris[$name], [System.UriKind]::Absolute, [ref]$parsedUri) -or $parsedUri.Scheme -ne 'https') {
			throw "$name is not an absolute https URI"
		}
	}
	Get-SpaWebConfigContent -TemplateBase64 $SpaWebConfigBase64 -ApiOrigin "https://$ApiHostName"
}

# Both pools run with No Managed Code, as ApplicationPoolIdentity, with the user profile loaded.
Invoke-Step -Step 'app pools' -Action {
	$manager = New-ServerManager
	try {
		foreach ($poolName in @($ApiPoolName, $SpaPoolName)) {
			$pool = $manager.ApplicationPools[$poolName]
			if ($null -eq $pool) {
				$pool = $manager.ApplicationPools.Add($poolName)
				Write-Host "created app pool $poolName"
			}
			if ($pool.ManagedRuntimeVersion -ne '') {
				$pool.ManagedRuntimeVersion = ''
			}
			if ($pool.ProcessModel.IdentityType -ne [Microsoft.Web.Administration.ProcessModelIdentityType]::ApplicationPoolIdentity) {
				$pool.ProcessModel.IdentityType = [Microsoft.Web.Administration.ProcessModelIdentityType]::ApplicationPoolIdentity
			}
			if (-not $pool.ProcessModel.LoadUserProfile) {
				$pool.ProcessModel.LoadUserProfile = $true
			}
		}
		$manager.CommitChanges()
	}
	finally {
		$manager.Dispose()
	}
}

# The API's settings live on its app pool in applicationHost.config, so an API deploy, which replaces
# the site's web.config, never removes them. The pool holds exactly these variables: any other is
# removed. ASPNETCORE_ENVIRONMENT is deliberately absent, so the API runs as Production.
Invoke-Step -Step 'API environment variables' -Action {
	$settings = [ordered]@{
		'KeyVault__Uri'                     = $KeyVaultUri
		'KeyVault__DataProtectionKeyId'     = $DataProtectionKeyId
		'Authentication__DmAuth__Authority' = $DmAuthAuthority
		'Cors__AllowedOrigins__0'           = "https://$SpaHostName"
		'AllowedHosts'                      = $ApiHostName
	}
	$manager = New-ServerManager
	try {
		$variables = $manager.ApplicationPools[$ApiPoolName].GetCollection('environmentVariables')

		$unexpected = @()
		foreach ($variable in $variables) {
			if (-not $settings.Contains([string]$variable['name'])) {
				$unexpected += $variable
			}
		}
		foreach ($variable in $unexpected) {
			Write-Host "removed environment variable $($variable['name'])"
			$variables.Remove($variable)
		}

		foreach ($name in $settings.Keys) {
			$value = [string]$settings[$name]
			$existing = $null
			foreach ($variable in $variables) {
				if ([string]$variable['name'] -eq $name) {
					$existing = $variable
				}
			}
			if ($null -eq $existing) {
				$element = $variables.CreateElement('add')
				$element['name'] = $name
				$element['value'] = $value
				[void]$variables.Add($element)
			}
			elseif ([string]$existing['value'] -cne $value) {
				$existing['value'] = $value
			}
		}
		$manager.CommitChanges()
	}
	finally {
		$manager.Dispose()
	}
}

# Each site has an http port-80 binding for its host name. Folders, sites and bindings are created
# only when absent; no https binding is created and no binding is changed or removed.
Invoke-Step -Step 'sites' -Action {
	$definitions = @(
		@{ Name = $ApiSiteName; Path = $ApiSitePath; Pool = $ApiPoolName; HostName = $ApiHostName },
		@{ Name = $SpaSiteName; Path = $SpaSitePath; Pool = $SpaPoolName; HostName = $SpaHostName }
	)
	foreach ($definition in $definitions) {
		if (-not (Test-Path -LiteralPath $definition.Path)) {
			New-Item -ItemType Directory -Path $definition.Path -Force | Out-Null
		}
	}
	$manager = New-ServerManager
	try {
		foreach ($definition in $definitions) {
			$bindingInformation = '*:80:' + $definition.HostName
			$site = $manager.Sites[$definition.Name]
			if ($null -eq $site) {
				$site = $manager.Sites.Add($definition.Name, 'http', $bindingInformation, $definition.Path)
				$site.Applications['/'].ApplicationPoolName = $definition.Pool
				Write-Host "created site $($definition.Name)"
				continue
			}
			$rootApplication = $site.Applications['/']
			if ($rootApplication.ApplicationPoolName -ne $definition.Pool) {
				$rootApplication.ApplicationPoolName = $definition.Pool
			}
			$rootDirectory = $rootApplication.VirtualDirectories['/']
			if ($rootDirectory.PhysicalPath -ne $definition.Path) {
				$rootDirectory.PhysicalPath = $definition.Path
			}
			$hasHttpBinding = $false
			foreach ($binding in $site.Bindings) {
				if ($binding.Protocol -eq 'http' -and $binding.BindingInformation -eq $bindingInformation) {
					$hasHttpBinding = $true
				}
			}
			if (-not $hasHttpBinding) {
				[void]$site.Bindings.Add($bindingInformation, 'http')
				Write-Host "added binding http $bindingInformation to $($definition.Name)"
			}
		}
		$manager.CommitChanges()
	}
	finally {
		$manager.Dispose()
	}
}

# The API's redirect lives in <location path="DMFitnessApi"> of applicationHost.config, because an API
# deploy replaces the web.config in the site's folder. The SPA's is in its own web.config. The rule is
# written only when absent or different, first in the location's rule list.
Invoke-Step -Step 'API HTTP to HTTPS redirect' -Action {
	$manager = New-ServerManager
	try {
		$rules = $manager.GetApplicationHostConfiguration().GetSection('system.webServer/rewrite/rules', $ApiSiteName).GetCollection()
		$desiredRule = New-RedirectRule -Rules $rules
		$existingRule = $null
		$existingIndex = 0
		$position = 0
		foreach ($rule in $rules) {
			if ($null -eq $existingRule -and [string]$rule['name'] -eq $RedirectRuleName) {
				$existingRule = $rule
				$existingIndex = $position
			}
			$position++
		}
		if ($null -ne $existingRule) {
			if ((Get-RewriteRuleSignature -Rule $existingRule) -ceq (Get-RewriteRuleSignature -Rule $desiredRule)) {
				return
			}
			$rules.Remove($existingRule)
		}
		[void]$rules.AddAt($existingIndex, $desiredRule)
		$manager.CommitChanges()
	}
	finally {
		$manager.Dispose()
	}
}

Invoke-Step -Step 'SPA web.config' -Action {
	$content = Get-SpaWebConfigContent -TemplateBase64 $SpaWebConfigBase64 -ApiOrigin "https://$ApiHostName"
	[System.IO.File]::WriteAllText((Join-Path $SpaSitePath 'web.config'), $content, $Utf8NoBom)
}

# The database, the API pool's Windows login and its database user, through Windows authentication as
# LocalSystem, which is a sysadmin on this instance. System.Data.SqlClient ships with .NET Framework,
# so this does not depend on sqlcmd.
Invoke-Step -Step 'database' -Action {
	$connection = New-Object System.Data.SqlClient.SqlConnection -ArgumentList $SqlConnectionString
	try {
		$connection.Open()

		Invoke-SqlBatch -Connection $connection -Sql @'
IF DB_ID(N'DMFitness') IS NULL
	CREATE DATABASE [DMFitness];
'@

		# The app pool exists by now, so its virtual account resolves; the retry covers the short delay
		# before Windows resolves a newly created pool's account.
		$createLoginSql = @'
IF NOT EXISTS (SELECT 1 FROM sys.server_principals WHERE name = N'IIS APPPOOL\DMFitnessApi')
	CREATE LOGIN [IIS APPPOOL\DMFitnessApi] FROM WINDOWS;
'@
		$attempt = 1
		while ($true) {
			try {
				Invoke-SqlBatch -Connection $connection -Sql $createLoginSql
				break
			}
			catch {
				if ($attempt -ge 12) {
					throw
				}
				Write-Host "login IIS APPPOOL\DMFitnessApi not created yet (attempt $attempt): $($_.Exception.Message)"
				Start-Sleep -Seconds 5
				$attempt++
			}
		}

		# Every batch below runs inside the DMFitness database.
		$connection.ChangeDatabase($DatabaseName)

		Invoke-SqlBatch -Connection $connection -Sql @'
IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = N'IIS APPPOOL\DMFitnessApi')
	CREATE USER [IIS APPPOOL\DMFitnessApi] FOR LOGIN [IIS APPPOOL\DMFitnessApi];
'@

		Invoke-SqlBatch -Connection $connection -Sql @'
IF NOT EXISTS (
	SELECT 1
	FROM sys.database_role_members AS role_members
	JOIN sys.database_principals AS roles ON roles.principal_id = role_members.role_principal_id
	JOIN sys.database_principals AS members ON members.principal_id = role_members.member_principal_id
	WHERE roles.name = N'db_datareader' AND members.name = N'IIS APPPOOL\DMFitnessApi')
	ALTER ROLE [db_datareader] ADD MEMBER [IIS APPPOOL\DMFitnessApi];

IF NOT EXISTS (
	SELECT 1
	FROM sys.database_role_members AS role_members
	JOIN sys.database_principals AS roles ON roles.principal_id = role_members.role_principal_id
	JOIN sys.database_principals AS members ON members.principal_id = role_members.member_principal_id
	WHERE roles.name = N'db_datawriter' AND members.name = N'IIS APPPOOL\DMFitnessApi')
	ALTER ROLE [db_datawriter] ADD MEMBER [IIS APPPOOL\DMFitnessApi];
'@

		# Takes the user out of every role but those two.
		Invoke-SqlBatch -Connection $connection -Sql @'
DECLARE @roleName sysname;
DECLARE @statement nvarchar(max);
DECLARE extra_roles CURSOR LOCAL STATIC FOR
	SELECT roles.name
	FROM sys.database_role_members AS role_members
	JOIN sys.database_principals AS roles ON roles.principal_id = role_members.role_principal_id
	JOIN sys.database_principals AS members ON members.principal_id = role_members.member_principal_id
	WHERE members.name = N'IIS APPPOOL\DMFitnessApi'
		AND roles.name NOT IN (N'db_datareader', N'db_datawriter');
OPEN extra_roles;
FETCH NEXT FROM extra_roles INTO @roleName;
WHILE @@FETCH_STATUS = 0
BEGIN
	SET @statement = N'ALTER ROLE ' + QUOTENAME(@roleName) + N' DROP MEMBER [IIS APPPOOL\DMFitnessApi];';
	EXEC sys.sp_executesql @statement;
	FETCH NEXT FROM extra_roles INTO @roleName;
END;
CLOSE extra_roles;
DEALLOCATE extra_roles;
'@
	}
	finally {
		$connection.Dispose()
	}
}

Write-StepOk -Step 'bootstrap-dmfitness'
try {
	Stop-Transcript | Out-Null
}
catch {
	# Every step has succeeded; a transcript that cannot close does not undo the configuration.
	Write-Host "transcript could not be stopped: $($_.Exception.Message)"
}
exit 0
