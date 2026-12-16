<#
.SYNOPSIS
	Copies the production Azure SQL database into the local Aspire SQL Server container.

.DESCRIPTION
	1. Exports the Azure SQL database to a .bacpac with sqlpackage (Entra ID "Active Directory Default" auth,
	   i.e. the identity from `az login`).
	2. Drops and recreates the local database in the Aspire container (127.0.0.1,<LocalPort>).
	3. Imports the .bacpac into the local database.

	Prerequisites:
	  - `az login` done and your public IP allowed on the Azure SQL server firewall
		(az sql server firewall-rule create -g <rg> -s <server> -n dev-<name> --start-ip-address <ip> --end-ip-address <ip>)
	  - `dotnet tool install -g microsoft.sqlpackage`
	  - The Aspire AppHost SQL container is running (start ReceptyOksSolution.AppHost once; the container is persistent).
	  - SA password: read from the AppHost user-secrets (Parameters:sql-password) unless -SaPassword is given.

.EXAMPLE
	.\scripts\Import-ProductionDatabase.ps1

.EXAMPLE
	.\scripts\Import-ProductionDatabase.ps1 -SkipExport -BacpacPath .\artifacts\receptyoksdb-20251216.bacpac
#>
[CmdletBinding()]
param(
	[string] $SqlServerFqdn = 'receptyoks-sql-rguak5.database.windows.net',
	[string] $SourceDatabase = 'receptyoksdb',
	# The Aspire container publishes 127.0.0.1:<port> only, so 'localhost' (IPv6 ::1) would be refused.
	[string] $LocalHost = '127.0.0.1',
	[int]    $LocalPort = 14330,
	[string] $LocalDatabase = 'ReceptyOks',
	[string] $BacpacPath,
	[string] $SaPassword,
	[string] $AppHostUserSecretsId = '6c043737-c86a-4f5a-a338-68fb2287ef8a',
	[switch] $SkipExport
)

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot

if (-not (Get-Command sqlpackage -ErrorAction SilentlyContinue)) {
	throw "sqlpackage not found. Install with: dotnet tool install -g microsoft.sqlpackage"
}

if (-not $BacpacPath) {
	$artifacts = Join-Path $repoRoot 'artifacts'
	New-Item -ItemType Directory -Path $artifacts -Force | Out-Null
	$BacpacPath = Join-Path $artifacts ("{0}-{1:yyyyMMdd-HHmmss}.bacpac" -f $SourceDatabase, (Get-Date))
}

if (-not $SaPassword) {
	$secret = dotnet user-secrets list --id $AppHostUserSecretsId |
		Where-Object { $_ -like 'Parameters:sql-password*' } |
		Select-Object -First 1
	if (-not $secret) {
		throw "Parameters:sql-password not found in AppHost user-secrets ($AppHostUserSecretsId). Pass -SaPassword."
	}
	$SaPassword = ($secret -split '=', 2)[1].Trim()
}

$localServer = "$LocalHost,$LocalPort"
$masterConnection = "Server=$localServer;Initial Catalog=master;User ID=sa;Password=$SaPassword;TrustServerCertificate=True;Encrypt=True"

function Invoke-LocalSql([string] $Sql) {
	# Microsoft.Data.SqlClient is shipped with sqlpackage; fall back to System.Data.SqlClient.
	$connection = New-Object System.Data.SqlClient.SqlConnection $masterConnection
	$connection.Open()
	try {
		$command = $connection.CreateCommand()
		$command.CommandText = $Sql
		$command.CommandTimeout = 120
		[void] $command.ExecuteNonQuery()
	}
	finally {
		$connection.Dispose()
	}
}

if (-not $SkipExport) {
	Write-Host "Exporting $SourceDatabase from $SqlServerFqdn to $BacpacPath ..." -ForegroundColor Cyan
	$sourceConnection = "Server=tcp:$SqlServerFqdn,1433;Initial Catalog=$SourceDatabase;Authentication=Active Directory Default;Encrypt=True;TrustServerCertificate=False;Connection Timeout=60"
	sqlpackage /Action:Export /SourceConnectionString:"$sourceConnection" /TargetFile:"$BacpacPath" /p:CommandTimeout=600
	if ($LASTEXITCODE -ne 0) { throw "sqlpackage export failed with exit code $LASTEXITCODE" }
}
elseif (-not (Test-Path $BacpacPath)) {
	throw "Bacpac file not found: $BacpacPath"
}

Write-Host "Recreating local database [$LocalDatabase] on $localServer ..." -ForegroundColor Cyan
Invoke-LocalSql @"
IF DB_ID(N'$LocalDatabase') IS NOT NULL
BEGIN
	ALTER DATABASE [$LocalDatabase] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
	DROP DATABASE [$LocalDatabase];
END
"@

# sqlpackage Import requires the target database to not exist (it creates it).
Write-Host "Importing $BacpacPath into [$LocalDatabase] ..." -ForegroundColor Cyan
$targetConnection = "Server=$localServer;Initial Catalog=$LocalDatabase;User ID=sa;Password=$SaPassword;TrustServerCertificate=True;Encrypt=True"
sqlpackage /Action:Import /SourceFile:"$BacpacPath" /TargetConnectionString:"$targetConnection" /p:CommandTimeout=600
if ($LASTEXITCODE -ne 0) { throw "sqlpackage import failed with exit code $LASTEXITCODE" }

Write-Host "Done. Local [$LocalDatabase] is now a copy of $SourceDatabase. Bacpac kept at $BacpacPath" -ForegroundColor Green
