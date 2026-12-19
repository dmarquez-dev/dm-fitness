<#
.SYNOPSIS
	Proves a built EF Core migration bundle against a real SQL Server.

.DESCRIPTION
	Run under Windows PowerShell 5.1, on the operating system the bundle targets. It creates a database
	named DMFitness_Test_ followed by 32 hexadecimal digits, runs the bundle on it twice, and drops it
	whatever happened. It touches no other database.

	The bundle is run by Invoke-MigrationBundle, taken from infra/scripts/deploy-dmfitness.ps1, so the
	function that runs it in production is proven with it.

	It exits 0 only when both runs exit 0, the first leaves one Exercises row per record of the seed file
	and creates DataProtectionKeys, and the second changes no row of Exercises or __EFMigrationsHistory.
	Otherwise it prints the reason on a [FAIL] line and exits 1.
	This file is ASCII only: Windows PowerShell 5.1 misreads non-ASCII text in a BOM-less script.

.PARAMETER BundlePath
	The bundle executable.

.PARAMETER ServerConnectionString
	A SQL Server connection string with no database keyword, for an account that can create databases.
#>
[CmdletBinding()]
param(
	[Parameter(Mandatory = $true)]
	[string]$BundlePath,

	[Parameter(Mandatory = $true)]
	[string]$ServerConnectionString
)

$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'

$RepositoryRoot = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$DeployScriptPath = Join-Path $RepositoryRoot 'infra\scripts\deploy-dmfitness.ps1'
$SeedPath = Join-Path $RepositoryRoot 'src\DMFitness.Infrastructure\Persistence\Seed\exercises.json'
$DatabaseName = 'DMFitness_Test_' + [System.Guid]::NewGuid().ToString('N')
$WorkingDirectory = Join-Path ([System.IO.Path]::GetTempPath()) $DatabaseName
$BundleTimeoutSeconds = 300

# Returns the text of one function of a script, without running the script.
function Get-FunctionText {
	param(
		[string]$Path,
		[string]$Name
	)

	$tokens = $null
	$parseErrors = $null
	$syntaxTree = [System.Management.Automation.Language.Parser]::ParseFile($Path, [ref]$tokens, [ref]$parseErrors)
	$definition = $syntaxTree.Find({
			param($node)
			$node -is [System.Management.Automation.Language.FunctionDefinitionAst] -and $node.Name -eq $Name
		}, $true)
	if ($null -eq $definition) {
		throw "$Path has no function $Name"
	}
	return $definition.Extent.Text
}

# Runs one statement on its own unpooled connection and returns its first value, or null.
function Invoke-SqlScalar {
	param(
		[string]$ConnectionString,
		[string]$Sql
	)

	$connection = New-Object System.Data.SqlClient.SqlConnection -ArgumentList $ConnectionString
	try {
		$connection.Open()
		$command = $connection.CreateCommand()
		$command.CommandText = $Sql
		$command.CommandTimeout = 120
		return $command.ExecuteScalar()
	}
	finally {
		$connection.Dispose()
	}
}

# Returns a hash over every column of every row of a table, so any changed row changes it.
function Get-TableHash {
	param(
		[string]$ConnectionString,
		[string]$Table,
		[string]$KeyColumn
	)

	return [string](Invoke-SqlScalar -ConnectionString $ConnectionString -Sql @"
SELECT CONVERT(varchar(64), HASHBYTES('SHA2_256', (SELECT * FROM [$Table] ORDER BY [$KeyColumn] FOR JSON PATH, INCLUDE_NULL_VALUES)), 2);
"@)
}

$failure = $null
$serverConnection = $null
try {
	$BundlePath = (Resolve-Path -LiteralPath $BundlePath).ProviderPath
	. ([scriptblock]::Create((Get-FunctionText -Path $DeployScriptPath -Name 'Invoke-MigrationBundle')))

	$seedRecords = ConvertFrom-Json -InputObject ([System.IO.File]::ReadAllText($SeedPath))
	$expectedCount = @($seedRecords).Count
	if ($expectedCount -eq 0) {
		throw "$SeedPath holds no record"
	}

	$builder = New-Object System.Data.SqlClient.SqlConnectionStringBuilder -ArgumentList $ServerConnectionString
	if ($builder['Initial Catalog'] -or $builder['AttachDbFilename']) {
		throw 'ServerConnectionString must not name a database'
	}
	# No pooling, so no idle connection of this script holds the database open when it is dropped.
	$builder['Pooling'] = $false
	$builder['Initial Catalog'] = 'master'
	$serverConnection = $builder.ConnectionString
	$builder['Initial Catalog'] = $DatabaseName
	$databaseConnection = $builder.ConnectionString

	New-Item -ItemType Directory -Path $WorkingDirectory | Out-Null
	[void](Invoke-SqlScalar -ConnectionString $serverConnection -Sql "CREATE DATABASE [$DatabaseName];")
	Write-Host "[OK] created $DatabaseName"

	Invoke-MigrationBundle -Path $BundlePath -ConnectionString $databaseConnection -WorkingDirectory $WorkingDirectory -TimeoutSeconds $BundleTimeoutSeconds
	$count = Invoke-SqlScalar -ConnectionString $databaseConnection -Sql 'SELECT COUNT(*) FROM [Exercises];'
	if ($count -ne $expectedCount) {
		throw "the first run left $count rows in Exercises, expected $expectedCount, one per record of the seed file"
	}
	$keysTable = Invoke-SqlScalar -ConnectionString $databaseConnection -Sql "SELECT OBJECT_ID(N'DataProtectionKeys', N'U');"
	if ($keysTable -is [System.DBNull]) {
		throw 'the first run did not create the table DataProtectionKeys'
	}
	Write-Host "[OK] first run ($count rows in Exercises)"

	$tables = [ordered]@{ 'Exercises' = 'Id'; '__EFMigrationsHistory' = 'MigrationId' }
	$hashes = @{}
	foreach ($table in $tables.Keys) {
		$hashes[$table] = Get-TableHash -ConnectionString $databaseConnection -Table $table -KeyColumn $tables[$table]
	}
	Invoke-MigrationBundle -Path $BundlePath -ConnectionString $databaseConnection -WorkingDirectory $WorkingDirectory -TimeoutSeconds $BundleTimeoutSeconds
	foreach ($table in $tables.Keys) {
		$hash = Get-TableHash -ConnectionString $databaseConnection -Table $table -KeyColumn $tables[$table]
		if ($hash -cne $hashes[$table]) {
			throw "the second run changed the rows of $table"
		}
	}
	Write-Host '[OK] second run (no row changed)'
}
catch {
	$failure = $_.Exception.Message
}
finally {
	if ($null -ne $serverConnection) {
		try {
			[void](Invoke-SqlScalar -ConnectionString $serverConnection -Sql @"
IF DB_ID(N'$DatabaseName') IS NOT NULL
BEGIN
	ALTER DATABASE [$DatabaseName] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
	DROP DATABASE [$DatabaseName];
END;
"@)
			Write-Host "[OK] cleanup ($DatabaseName is gone)"
		}
		catch {
			$failure = (@($failure, "$DatabaseName could not be dropped: $($_.Exception.Message)") | Where-Object { $_ }) -join '; '
		}
	}
	if (Test-Path -LiteralPath $WorkingDirectory) {
		Remove-Item -LiteralPath $WorkingDirectory -Recurse -Force -ErrorAction SilentlyContinue
	}
}

if ($failure) {
	Write-Host "[FAIL] test-migration-bundle: $(($failure -replace '[\r\n]+', ' ').Trim())"
	exit 1
}
Write-Host '[OK] test-migration-bundle'
exit 0
