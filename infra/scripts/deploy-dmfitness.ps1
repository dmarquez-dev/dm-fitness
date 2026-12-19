<#
.SYNOPSIS
	Deploys a DM Fitness package, the API or the SPA, from blob storage to its IIS site on the shared VM.

.DESCRIPTION
	Delivered inline by the deploy-dmfitness-api or deploy-dmfitness-spa managed Run Command, which the
	deploy jobs of the CI/CD workflow create, and run under Windows PowerShell 5.1 as LocalSystem. DM Auth
	runs on the same VM; this script touches only DM Fitness's own pool, site folders and staging folders.

	Steps, in order: parameters, startup, download, verify, extract, package, then migrations and
	api site for the API or spa site for the SPA, then deploy-dmfitness.
	  - parameters checks the five parameters and touches nothing on the machine.
	  - startup requires C:\ProgramData\DMBootstrap, which the dm-auth repository's bootstrap-host.ps1
	    creates with access for SYSTEM and Administrators only, and never creates it: a folder created
	    here would inherit the permissions of C:\ProgramData. It recreates the staging folder
	    deploy-dmfitness\api or deploy-dmfitness\spa inside it, which inherits the restricted access.
	  - download takes a token for https://storage.azure.com/ from the instance metadata service, as
	    the VM's system-assigned identity, and fetches the package with it, and for the API also the
	    migration bundle. The token is never written anywhere.
	  - verify compares the SHA-256 of each downloaded file with the expected one, before anything is
	    extracted or run.
	  - package checks the extracted files before the pool or any site folder is touched.
	  - migrations (API only) runs the EF Core migration bundle against database DMFitness, which also
	    seeds the exercise catalog, after app pool DMFitnessApi has stopped and before any file of the
	    site changes. When it fails, the pool is started again on the old files; the migrations that
	    completed before the failing one stay applied.
	  - api site stops the pool before migrations, then mirrors the package into the site folder and
	    starts the pool. Once the stop has been requested, any failure first tries to start the pool.
	  - spa site copies the package into the site folder without deleting anything there, never copies
	    a file named web.config, and copies index.html last.
	The script writes no IIS configuration: stopping and starting the pool are runtime operations.

	Protocol: each completed step writes "[OK] <step>"; a failure writes "[FAIL] <step>: <reason>" and
	exits 1; a successful run ends with "[OK] deploy-dmfitness" and exits 0. Nothing else reaches the
	output: robocopy and the bundle write to files in the staging folder.
	This file is ASCII only: Windows PowerShell 5.1 misreads non-ASCII text in a BOM-less script.

.PARAMETER Target
	Api or Spa, case-sensitive.

.PARAMETER PackageUrl
	Absolute https URL of the package blob, on a host ending in .blob.core.windows.net, with no query
	string and no user information.

.PARAMETER PackageSha256
	SHA-256 of the package as 64 hexadecimal characters.

.PARAMETER BundleUrl
	Target Api: required, the URL of the migration bundle blob, under the same rules as PackageUrl.
	Target Spa: must be empty or absent.

.PARAMETER BundleSha256
	Target Api: required, SHA-256 of the migration bundle as 64 hexadecimal characters. Target Spa: must
	be empty or absent.
#>
[CmdletBinding()]
param(
	[Parameter(Mandatory = $true)]
	[AllowEmptyString()]
	[string]$Target,

	[Parameter(Mandatory = $true)]
	[AllowEmptyString()]
	[string]$PackageUrl,

	[Parameter(Mandatory = $true)]
	[AllowEmptyString()]
	[string]$PackageSha256,

	[string]$BundleUrl,

	[string]$BundleSha256
)

$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
$WarningPreference = 'SilentlyContinue'

$BootstrapRoot = 'C:\ProgramData\DMBootstrap'
$StagingRoot = Join-Path $BootstrapRoot 'deploy-dmfitness'
$ImdsTokenUrl = 'http://169.254.169.254/metadata/identity/oauth2/token?api-version=2018-02-01&resource=https://storage.azure.com/'
$BlobApiVersion = '2020-04-08'
$BlobHostSuffix = '.blob.core.windows.net'
$ApiPoolName = 'DMFitnessApi'
$ApiSitePath = 'C:\inetpub\dmfitness\api'
$SpaSitePath = 'C:\inetpub\dmfitness\spa'
$SpaWebConfigPath = Join-Path $SpaSitePath 'web.config'
$SqlConnectionString = 'Server=.\SQLEXPRESS;Database=DMFitness;Integrated Security=SSPI;TrustServerCertificate=True;Connect Timeout=60'
$MigrationTimeoutSeconds = 300
$WebAdministrationPath = Join-Path $env:SystemRoot 'System32\inetsrv\Microsoft.Web.Administration.dll'
$RobocopyPath = Join-Path $env:SystemRoot 'System32\robocopy.exe'
# Longer than the 90 seconds IIS gives a worker process to shut down by default.
$PoolWaitSeconds = 120

$script:CurrentStep = 'parameters'
$script:ApiPoolStopRequested = $false
$script:ApiPoolStarted = $false
$script:StagingPath = $null

function Write-StepOk {
	param([string]$Detail)

	if ($Detail) {
		Write-Host "[OK] $($script:CurrentStep) ($Detail)"
	}
	else {
		Write-Host "[OK] $($script:CurrentStep)"
	}
}

# Runs one step: names it for any failure raised inside it, discards whatever it would write to the
# output stream except a last value, which becomes the detail, and writes its [OK] line when it returns.
function Invoke-Step {
	param(
		[string]$Step,
		[scriptblock]$Action
	)

	$script:CurrentStep = $Step
	$detail = [string](& $Action | Select-Object -Last 1)
	Write-StepOk -Detail $detail
}

# Throws unless Url is an absolute https URL on a blob storage host, with no query string and no user
# information. The value is not echoed: a refused URL may carry a signature.
function Assert-BlobUrl {
	param(
		[string]$Name,
		[string]$Url
	)

	$uri = $null
	$isValid = [System.Uri]::TryCreate($Url, [System.UriKind]::Absolute, [ref]$uri) -and
		$uri.Scheme -ceq 'https' -and
		$uri.Host.Length -gt $BlobHostSuffix.Length -and
		$uri.Host.EndsWith($BlobHostSuffix, [System.StringComparison]::OrdinalIgnoreCase) -and
		-not $Url.Contains('?') -and
		[string]::IsNullOrEmpty($uri.UserInfo)
	if (-not $isValid) {
		throw "$Name must be an absolute https URL on a host ending in $BlobHostSuffix, with no query string and no user information"
	}
}

function Assert-Sha256 {
	param(
		[string]$Name,
		[string]$Value
	)

	if ($Value -notmatch '\A[0-9A-Fa-f]{64}\z') {
		throw "$Name must be exactly 64 hexadecimal characters (got $($Value.Length) characters)"
	}
}

# Downloads one blob as the VM's managed identity and returns its size.
function Save-Blob {
	param(
		[string]$Name,
		[string]$Url,
		[string]$Path,
		[string]$AccessToken
	)

	try {
		Invoke-WebRequest -Uri $Url -Headers @{ Authorization = "Bearer $AccessToken"; 'x-ms-version' = $BlobApiVersion } -Method Get -OutFile $Path -UseBasicParsing -TimeoutSec 120
	}
	catch {
		throw "the blob request for the $Name failed: $($_.Exception.Message)"
	}
	if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) {
		throw "the blob request for the $Name wrote no file"
	}
	$length = (Get-Item -LiteralPath $Path).Length
	if ($length -eq 0) {
		throw "the downloaded $Name is empty"
	}
	return $length
}

function Assert-FileHash {
	param(
		[string]$Name,
		[string]$Path,
		[string]$ExpectedSha256
	)

	$actualSha256 = (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash
	if ($actualSha256 -ne $ExpectedSha256) {
		throw "SHA-256 of the $Name is $($actualSha256.ToLowerInvariant()), expected $($ExpectedSha256.ToLowerInvariant())"
	}
}

function New-ServerManager {
	return New-Object Microsoft.Web.Administration.ServerManager
}

# Reads the runtime state of the API pool and the number of its worker processes. A new
# ServerManager per read, so no state is served from an earlier read.
function Get-ApiPoolStatus {
	$manager = New-ServerManager
	try {
		$pool = $manager.ApplicationPools[$ApiPoolName]
		if ($null -eq $pool) {
			throw "app pool $ApiPoolName does not exist"
		}
		return [pscustomobject]@{
			State           = [string]$pool.State
			WorkerProcesses = @($pool.WorkerProcesses).Count
		}
	}
	finally {
		$manager.Dispose()
	}
}

function Invoke-ApiPoolOperation {
	param([string]$Operation)

	$manager = New-ServerManager
	try {
		$pool = $manager.ApplicationPools[$ApiPoolName]
		if ($null -eq $pool) {
			throw "app pool $ApiPoolName does not exist"
		}
		if ($Operation -eq 'Stop') {
			[void]$pool.Stop()
		}
		else {
			[void]$pool.Start()
		}
	}
	finally {
		$manager.Dispose()
	}
}

# Stops the API pool and waits until it reports Stopped with no worker process left, so no file
# under the site is held open when it is mirrored.
function Stop-ApiPool {
	$status = Get-ApiPoolStatus
	# Set before the stop is requested: a stop that fails part way may still have stopped the pool.
	$script:ApiPoolStopRequested = $true
	if ($status.State -ne 'Stopped' -and $status.State -ne 'Stopping') {
		Invoke-ApiPoolOperation -Operation 'Stop'
	}
	$deadline = [System.DateTime]::UtcNow.AddSeconds($PoolWaitSeconds)
	while ($true) {
		$status = Get-ApiPoolStatus
		if ($status.State -eq 'Stopped' -and $status.WorkerProcesses -eq 0) {
			return
		}
		if ([System.DateTime]::UtcNow -ge $deadline) {
			throw "app pool $ApiPoolName did not stop within $PoolWaitSeconds seconds (state $($status.State), $($status.WorkerProcesses) worker processes)"
		}
		Start-Sleep -Seconds 1
	}
}

# Starts the API pool and waits until it reports Started. A refused start is tried again until the
# deadline, because IIS refuses one while the pool is still stopping.
function Start-ApiPool {
	$deadline = [System.DateTime]::UtcNow.AddSeconds($PoolWaitSeconds)
	$lastError = 'none'
	while ($true) {
		$status = Get-ApiPoolStatus
		if ($status.State -eq 'Started') {
			$script:ApiPoolStarted = $true
			return
		}
		if ([System.DateTime]::UtcNow -ge $deadline) {
			throw "app pool $ApiPoolName did not start within $PoolWaitSeconds seconds (state $($status.State), last error: $lastError)"
		}
		if ($status.State -ne 'Starting') {
			try {
				Invoke-ApiPoolOperation -Operation 'Start'
			}
			catch {
				$lastError = $_.Exception.Message
			}
		}
		Start-Sleep -Seconds 1
	}
}

# Runs robocopy with its output in robocopy.log in the staging folder, and fails on exit code 8 or
# above: the codes below 8 report success, with or without files copied or extra files seen.
function Invoke-Robocopy {
	param(
		[string]$Source,
		[string]$Destination,
		[string[]]$Options
	)

	$logPath = Join-Path $script:StagingPath 'robocopy.log'
	$arguments = @($Source, $Destination) + $Options + @('/R:5', '/W:2', '/NP', "/LOG+:$logPath")
	& $RobocopyPath @arguments | Out-Null
	$exitCode = $LASTEXITCODE
	if ($exitCode -ge 8) {
		throw "robocopy from $Source to $Destination exited with code $exitCode (see $logPath)"
	}
}

# Runs an EF Core migration bundle and returns when it has exited 0 within TimeoutSeconds. Otherwise it
# throws, and no process of the bundle is left running. The bundle's output goes to bundle-stdout.log
# and bundle-stderr.log in WorkingDirectory, and its native files are extracted to bundle-extract there,
# because the temporary folder of LocalSystem is shared.
# It reads nothing but its parameters, so it can be extracted from this file and run on its own.
function Invoke-MigrationBundle {
	param(
		[string]$Path,
		[string]$ConnectionString,
		[string]$WorkingDirectory,
		[int]$TimeoutSeconds
	)

	$ErrorActionPreference = 'Stop'
	$extractPath = Join-Path $WorkingDirectory 'bundle-extract'
	$outputPath = Join-Path $WorkingDirectory 'bundle-stdout.log'
	$errorPath = Join-Path $WorkingDirectory 'bundle-stderr.log'
	New-Item -ItemType Directory -Path $extractPath -Force | Out-Null

	# Quoted as Windows programs parse their command line: backslashes are doubled before a quote,
	# including the closing one, and a quote is escaped with a backslash.
	$quotedConnectionString = '"' + (($ConnectionString -replace '(\\*)"', '$1$1\"') -replace '(\\+)\z', '$1$1') + '"'

	$startInfo = New-Object System.Diagnostics.ProcessStartInfo
	$startInfo.FileName = $Path
	$startInfo.Arguments = "--no-color --prefix-output --connection $quotedConnectionString"
	$startInfo.WorkingDirectory = $WorkingDirectory
	$startInfo.UseShellExecute = $false
	$startInfo.CreateNoWindow = $true
	$startInfo.RedirectStandardOutput = $true
	$startInfo.RedirectStandardError = $true
	$startInfo.EnvironmentVariables['ASPNETCORE_ENVIRONMENT'] = 'Production'
	$startInfo.EnvironmentVariables['DOTNET_BUNDLE_EXTRACT_BASE_DIR'] = $extractPath

	$process = New-Object System.Diagnostics.Process
	$process.StartInfo = $startInfo
	$started = $false
	$outputFile = $null
	$errorFile = $null
	try {
		$outputFile = [System.IO.File]::Create($outputPath)
		$errorFile = [System.IO.File]::Create($errorPath)
		$started = $process.Start()
		# Both streams are copied while the bundle runs, so it never blocks on a full pipe.
		[System.Threading.Tasks.Task[]]$copies = @(
			$process.StandardOutput.BaseStream.CopyToAsync($outputFile),
			$process.StandardError.BaseStream.CopyToAsync($errorFile)
		)
		if (-not $process.WaitForExit($TimeoutSeconds * 1000)) {
			throw "the migration bundle did not finish within its budget of $TimeoutSeconds seconds and was stopped"
		}
		[void][System.Threading.Tasks.Task]::WaitAll($copies, 10000)
		$exitCode = $process.ExitCode
	}
	finally {
		if ($started -and -not $process.HasExited) {
			try {
				$process.Kill()
			}
			catch {
				# It may have exited since the check above; the wait below decides.
				Write-Verbose $_.Exception.Message
			}
			if (-not $process.WaitForExit(30000)) {
				throw "the migration bundle (process $($process.Id)) was still running 30 seconds after it was told to stop, with a budget of $TimeoutSeconds seconds"
			}
		}
		$process.Dispose()
		foreach ($file in @($outputFile, $errorFile)) {
			if ($null -ne $file) {
				$file.Dispose()
			}
		}
	}

	if ($exitCode -eq 0) {
		return
	}

	# The bundle writes the message of a failure on "error:" lines and its stack trace on "info:" lines,
	# both to standard output. A bundle that could not start at all, for example for want of the .NET
	# runtime, writes no such line, so the first line of standard error stands in.
	$errorLines = @([System.IO.File]::ReadAllLines($outputPath) |
		Where-Object { $_.StartsWith('error:', [System.StringComparison]::Ordinal) } |
		ForEach-Object { $_.Substring('error:'.Length).Trim() } |
		Where-Object { $_ })
	if ($errorLines.Count -eq 0) {
		$errorLines = @([System.IO.File]::ReadAllLines($errorPath) |
			ForEach-Object { $_.Trim() } |
			Where-Object { $_ } |
			Select-Object -First 1)
	}
	$errorText = $errorLines -join ' '
	if ($errorText.Length -gt 1000) {
		$errorText = $errorText.Substring(0, 1000)
	}
	throw "the migration bundle exited with code ${exitCode}: $errorText"
}

# Writes the one [FAIL] line and exits 1. If the API pool was told to stop and has not been started
# again, starting it is attempted first, so a failed deploy does not leave the API down.
function Stop-WithFailure {
	param(
		[string]$Step,
		[string]$Reason
	)

	# Bounded, so the line and what is added to it below stay within the output a Run Command keeps.
	$singleLineReason = ($Reason -replace '[\r\n]+', ' ').Trim()
	if ($singleLineReason.Length -gt 1500) {
		$singleLineReason = $singleLineReason.Substring(0, 1500)
	}
	if ($script:ApiPoolStopRequested -and -not $script:ApiPoolStarted) {
		try {
			Start-ApiPool
			$singleLineReason = "$singleLineReason; app pool $ApiPoolName was started again"
		}
		catch {
			$startError = ($_.Exception.Message -replace '[\r\n]+', ' ').Trim()
			$singleLineReason = "$singleLineReason; starting app pool $ApiPoolName again also failed: $startError"
		}
	}
	Write-Host "[FAIL] ${Step}: $singleLineReason"
	exit 1
}

# Any terminating error that escapes the enclosing catch below still ends in one [FAIL] line and
# exit 1.
trap {
	Stop-WithFailure -Step $script:CurrentStep -Reason $_.Exception.Message
}

try {
	Invoke-Step -Step 'parameters' -Action {
		if ($Target -cne 'Api' -and $Target -cne 'Spa') {
			throw 'Target must be Api or Spa'
		}
		Assert-BlobUrl -Name 'PackageUrl' -Url $PackageUrl
		Assert-Sha256 -Name 'PackageSha256' -Value $PackageSha256
		if ($Target -ceq 'Api') {
			if (-not $BundleUrl -or -not $BundleSha256) {
				throw 'BundleUrl and BundleSha256 are required when Target is Api'
			}
			Assert-BlobUrl -Name 'BundleUrl' -Url $BundleUrl
			Assert-Sha256 -Name 'BundleSha256' -Value $BundleSha256
		}
		elseif ($BundleUrl -or $BundleSha256) {
			throw 'BundleUrl and BundleSha256 must be empty when Target is Spa'
		}
	}

	$isApi = $Target -ceq 'Api'

	Invoke-Step -Step 'startup' -Action {
		if (-not (Test-Path -LiteralPath $BootstrapRoot -PathType Container)) {
			throw "$BootstrapRoot does not exist; deploy the shared host (bootstrap-host) first"
		}
		$script:StagingPath = Join-Path $StagingRoot $Target.ToLowerInvariant()
		if (Test-Path -LiteralPath $script:StagingPath) {
			Remove-Item -LiteralPath $script:StagingPath -Recurse -Force
		}
		New-Item -ItemType Directory -Path $script:StagingPath | Out-Null
	}

	$packagePath = Join-Path $script:StagingPath 'package.zip'
	$extractPath = Join-Path $script:StagingPath 'package'
	$bundlePath = Join-Path $script:StagingPath 'efbundle.exe'

	Invoke-Step -Step 'download' -Action {
		[Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12
		try {
			$tokenResponse = Invoke-RestMethod -Uri $ImdsTokenUrl -Headers @{ Metadata = 'true' } -Method Get -UseBasicParsing -TimeoutSec 60
		}
		catch {
			throw "the managed identity token request to the instance metadata service failed: $($_.Exception.Message)"
		}
		$accessToken = [string]$tokenResponse.access_token
		if (-not $accessToken) {
			throw 'the instance metadata service returned no access token'
		}
		$packageLength = Save-Blob -Name 'package' -Url $PackageUrl -Path $packagePath -AccessToken $accessToken
		if (-not $isApi) {
			return "$packageLength bytes"
		}
		$bundleLength = Save-Blob -Name 'migration bundle' -Url $BundleUrl -Path $bundlePath -AccessToken $accessToken
		return "$packageLength bytes, migration bundle $bundleLength bytes"
	}

	Invoke-Step -Step 'verify' -Action {
		Assert-FileHash -Name 'package' -Path $packagePath -ExpectedSha256 $PackageSha256
		if ($isApi) {
			Assert-FileHash -Name 'migration bundle' -Path $bundlePath -ExpectedSha256 $BundleSha256
		}
	}

	Invoke-Step -Step 'extract' -Action {
		Add-Type -AssemblyName System.IO.Compression.FileSystem
		[System.IO.Compression.ZipFile]::ExtractToDirectory($packagePath, $extractPath)
	}

	# Checks the extracted files only, so an empty or wrong package leaves the pool and the sites as
	# they were.
	Invoke-Step -Step 'package' -Action {
		$requiredFiles = if ($isApi) { @('DMFitness.Web.dll', 'web.config') } else { @('index.html') }
		$missingFiles = @($requiredFiles | Where-Object { -not (Test-Path -LiteralPath (Join-Path $extractPath $_) -PathType Leaf) })
		if ($missingFiles.Count -gt 0) {
			throw "the package has no $($missingFiles -join ' and no ') at its root"
		}
	}

	if ($isApi) {
		# The pool stop belongs to api site, so a failure to stop is reported as api site.
		$script:CurrentStep = 'api site'
		Add-Type -Path $WebAdministrationPath
		Stop-ApiPool

		Invoke-Step -Step 'migrations' -Action {
			Invoke-MigrationBundle -Path $bundlePath -ConnectionString $SqlConnectionString -WorkingDirectory $script:StagingPath -TimeoutSeconds $MigrationTimeoutSeconds
		}

		Invoke-Step -Step 'api site' -Action {
			Invoke-Robocopy -Source $extractPath -Destination $ApiSitePath -Options @('/MIR', '/IS', '/IT')
			Start-ApiPool
		}
	}
	else {
		# Nothing under the SPA site is deleted: neither copy mirrors or purges, and every file named
		# web.config, at any depth, is excluded from both.
		Invoke-Step -Step 'spa site' -Action {
			if (-not (Test-Path -LiteralPath $SpaWebConfigPath -PathType Leaf)) {
				throw "$SpaWebConfigPath does not exist; run the bootstrap-dmfitness Run Command, which writes it, before deploying the SPA"
			}

			# Every file except the root index.html, then that one alone, so the new index.html is served
			# only once every file it references is in place.
			$rootIndexPath = Join-Path $extractPath 'index.html'
			Invoke-Robocopy -Source $extractPath -Destination $SpaSitePath -Options @('/E', '/IS', '/IT', '/XF', 'web.config', $rootIndexPath)
			Invoke-Robocopy -Source $extractPath -Destination $SpaSitePath -Options @('index.html', '/IS', '/IT')
		}
	}

	$script:CurrentStep = 'deploy-dmfitness'
	Write-StepOk
}
catch {
	Stop-WithFailure -Step $script:CurrentStep -Reason $_.Exception.Message
}
exit 0
