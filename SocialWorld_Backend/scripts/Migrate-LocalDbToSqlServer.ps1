<#
.SYNOPSIS
Migrates SocialWorldDb from LocalDB to a full MS SQL Server instance, or installs a fresh schema on a new machine.

.DESCRIPTION
Portable across Windows machines with no hardcoded machine paths:
- Data migration mode (default): backs up SocialWorldDb from LocalDB (auto-starting LocalDB if stopped)
  into the target SQL Server's own default backup directory, restores it into the target's default
  data/log directories, and verifies DBCC CHECKDB plus migration/table/account counts.
- Fresh schema mode (-FreshSchema): creates the target database if absent and applies the repo's
  authoritative idempotent database/02-full-schema.sql (for a new machine without a LocalDB source).
- Supports both Windows Authentication (default) and SQL Server Authentication (-TargetCredential).

Media files (Media:Root) and Data Protection keys are not inside SQL Server and must be copied separately
when moving existing data; see docs/19-DEPLOYMENT-GUIDE.md.

.EXAMPLE
# Dry run (data migration from LocalDB to local SQLEXPRESS):
.\scripts\Migrate-LocalDbToSqlServer.ps1 -TargetServer 'localhost\SQLEXPRESS' -WhatIf

.EXAMPLE
# Real data migration using Windows Authentication:
.\scripts\Migrate-LocalDbToSqlServer.ps1 -TargetServer 'localhost\SQLEXPRESS'

.EXAMPLE
# Fresh install on a new machine (no LocalDB required) using SQL Authentication:
$cred = Get-Credential
.\scripts\Migrate-LocalDbToSqlServer.ps1 -TargetServer 'my-sql-host,1433' -TargetCredential $cred -FreshSchema
#>
[CmdletBinding(SupportsShouldProcess)]
param(
    [Parameter(Mandatory)] [string]$TargetServer,
    [string]$TargetDatabase = 'SocialWorldDb',
    [System.Management.Automation.PSCredential]$TargetCredential,
    [string]$SourceServer = '(localdb)\MSSQLLocalDB',
    [string]$SourceDatabase = 'SocialWorldDb',
    # Optional override. Defaults to the target SQL Server's InstanceDefaultBackupPath so the service account can read it.
    [string]$BackupFolder,
    [switch]$FreshSchema,
    [switch]$ReplaceTarget
)

$ErrorActionPreference = 'Stop'
$backendRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path

function Assert-Identifier([string]$Value, [string]$Name) {
    if ($Value -notmatch '^[A-Za-z0-9_]{1,128}$') {
        throw "$Name must contain only letters, numbers and underscores."
    }
}

function Get-SqlAuthArgs([System.Management.Automation.PSCredential]$Credential) {
    if ($null -eq $Credential) { return @('-E') }
    $plain = $Credential.GetNetworkCredential().Password
    return @('-U', $Credential.UserName, '-P', $plain)
}

function Invoke-Sql([string]$Server, [string]$Database, [string]$Query, [System.Management.Automation.PSCredential]$Credential = $null) {
    $authArgs = Get-SqlAuthArgs $Credential
    $sqlArgs = @('-S', $Server) + $authArgs + @('-C', '-d', $Database, '-b', '-W', '-h', '-1', '-s', '|', '-Q', $Query)
    $output = & sqlcmd @sqlArgs
    if ($LASTEXITCODE -ne 0) { throw "sqlcmd failed on $Server/$Database (exit $LASTEXITCODE)." }
    return @($output | Where-Object { $_ -and $_ -notmatch '^\(\d+ rows? affected\)$' })
}

function Invoke-SqlFile([string]$Server, [string]$Database, [string]$FilePath, [System.Management.Automation.PSCredential]$Credential = $null) {
    $authArgs = Get-SqlAuthArgs $Credential
    $sqlArgs = @('-S', $Server) + $authArgs + @('-C', '-d', $Database, '-b', '-i', $FilePath)
    & sqlcmd @sqlArgs
    if ($LASTEXITCODE -ne 0) { throw "sqlcmd failed running '$FilePath' on $Server/$Database (exit $LASTEXITCODE)." }
}

function Get-SqlScalar([string]$Server, [string]$Database, [string]$Query, [System.Management.Automation.PSCredential]$Credential = $null) {
    $lines = Invoke-Sql $Server $Database $Query $Credential
    if ($lines.Count -eq 0) { return '' }
    return ($lines[-1]).Trim()
}

Assert-Identifier $SourceDatabase 'SourceDatabase'
Assert-Identifier $TargetDatabase 'TargetDatabase'
if ($TargetServer -match '(?i)localdb') { throw 'TargetServer must be a full SQL Server instance, not LocalDB.' }
if (-not (Get-Command sqlcmd -ErrorAction SilentlyContinue)) {
    throw 'sqlcmd is required. Install SQL Server Command Line Utilities (winget install Microsoft.SQLServer.Sqlcmd).'
}

# Verify target reachability.
$versionLine = (Invoke-Sql $TargetServer 'master' 'SELECT @@VERSION;' $TargetCredential)[0]
Write-Output "Target reachable: $($versionLine.Trim())"

$targetExists = [int](Get-SqlScalar $TargetServer 'master' "SELECT COUNT(*) FROM sys.databases WHERE name = N'$TargetDatabase';" $TargetCredential)

if ($FreshSchema) {
    $schemaScript = Join-Path $backendRoot 'database\02-full-schema.sql'
    if (-not (Test-Path -LiteralPath $schemaScript -PathType Leaf)) {
        throw "Schema script not found: $schemaScript"
    }
    if (-not $PSCmdlet.ShouldProcess("$TargetServer/$TargetDatabase", 'Create database (if absent) and apply authoritative schema')) {
        Write-Output 'WhatIf: no changes made.'
        return
    }
    if ($targetExists -eq 0) {
        Invoke-Sql $TargetServer 'master' "CREATE DATABASE [$TargetDatabase];" $TargetCredential | Out-Null
        Write-Output "Created database [$TargetDatabase] on $TargetServer."
    } else {
        Write-Output "Database [$TargetDatabase] already exists; applying idempotent schema script."
    }
    Invoke-SqlFile $TargetServer $TargetDatabase $schemaScript $TargetCredential
    Invoke-Sql $TargetServer $TargetDatabase "DBCC CHECKDB (N'$TargetDatabase') WITH NO_INFOMSGS, ALL_ERRORMSGS;" $TargetCredential | Out-Null
    $migrations = Get-SqlScalar $TargetServer $TargetDatabase 'SELECT COUNT(*) FROM __EFMigrationsHistory;' $TargetCredential
    Write-Output "Fresh schema verified on $TargetServer/$TargetDatabase ($migrations migrations applied)."
} else {
    if ($targetExists -gt 0 -and -not $ReplaceTarget) {
        throw "Target database '$TargetDatabase' already exists on $TargetServer. Re-run with -ReplaceTarget to overwrite it, or -FreshSchema to apply idempotent migrations."
    }

    # Auto-start LocalDB if stopped on this machine.
    if ($SourceServer -match '(?i)localdb\\(.+)' -and (Get-Command sqllocaldb -ErrorAction SilentlyContinue)) {
        $instanceName = $Matches[1]
        & sqllocaldb start $instanceName | Out-Null
    }

    # Resolve portable backup folder: default to the target SQL Server's own backup directory.
    if ([string]::IsNullOrWhiteSpace($BackupFolder)) {
        $targetBackupDir = Get-SqlScalar $TargetServer 'master' "SELECT COALESCE(CAST(SERVERPROPERTY('InstanceDefaultBackupPath') AS nvarchar(260)), CAST(SERVERPROPERTY('InstanceDefaultDataPath') AS nvarchar(260)), N'');" $TargetCredential
        $BackupFolder = if (-not [string]::IsNullOrWhiteSpace($targetBackupDir)) {
            $targetBackupDir.TrimEnd('\')
        } else {
            Join-Path $env:TEMP 'SocialWorldBackups'
        }
    }

    $stamp = Get-Date -Format 'yyyyMMdd-HHmmss'
    $backup = Join-Path $BackupFolder "$SourceDatabase-$stamp.bak"
    $backupLiteral = $backup.Replace("'", "''")

    if (-not $PSCmdlet.ShouldProcess("$SourceServer/$SourceDatabase -> $TargetServer/$TargetDatabase", "Migrate database via $backup")) {
        Write-Output 'WhatIf: no changes made.'
        return
    }

    # 1. Source backup (read-only on the source) and verification.
    New-Item -ItemType Directory -Path $BackupFolder -Force | Out-Null
    Invoke-Sql $SourceServer 'master' "BACKUP DATABASE [$SourceDatabase] TO DISK = N'$backupLiteral' WITH COPY_ONLY, INIT, CHECKSUM, STATS = 10;" | Out-Null
    Invoke-Sql $SourceServer 'master' "RESTORE VERIFYONLY FROM DISK = N'$backupLiteral' WITH CHECKSUM;" | Out-Null
    Write-Output "Source backup verified: $backup"

    # 2. Build MOVE clauses into the target's default data/log folders.
    $paths = (Get-SqlScalar $TargetServer 'master' "SELECT CAST(SERVERPROPERTY('InstanceDefaultDataPath') AS nvarchar(260)) + N'|' + CAST(SERVERPROPERTY('InstanceDefaultLogPath') AS nvarchar(260));" $TargetCredential).Split('|')
    $dataPath = $paths[0].TrimEnd('\')
    $logPath = $paths[1].TrimEnd('\')

    try {
        Invoke-Sql $TargetServer 'master' "RESTORE VERIFYONLY FROM DISK = N'$backupLiteral' WITH CHECKSUM;" $TargetCredential | Out-Null
    } catch {
        throw "The target cannot read '$backup'. Pass -BackupFolder pointing to a folder readable by the target SQL Server service account. $($_.Exception.Message)"
    }

    $fileRows = Invoke-Sql $TargetServer 'master' "RESTORE FILELISTONLY FROM DISK = N'$backupLiteral';" $TargetCredential
    $files = foreach ($row in $fileRows) {
        $parts = $row -split '\|'
        if ($parts.Count -ge 3 -and $parts[2].Trim() -in @('D', 'L')) {
            [pscustomobject]@{ Logical = $parts[0].Trim(); Type = $parts[2].Trim() }
        }
    }

    $dataIndex = 0
    $options = foreach ($file in $files) {
        if ($file.Type -eq 'L') {
            $destination = Join-Path $logPath "${TargetDatabase}_$($file.Logical).ldf"
        } else {
            $extension = if ($dataIndex -eq 0) { 'mdf' } else { 'ndf' }
            $dataIndex++
            $destination = Join-Path $dataPath "${TargetDatabase}_$($file.Logical).$extension"
        }
        "MOVE N'$($file.Logical.Replace("'", "''"))' TO N'$($destination.Replace("'", "''"))'"
    }
    $options = @($options)
    if ($ReplaceTarget) { $options += 'REPLACE' }
    $options += 'RECOVERY', 'STATS = 10'

    # 3. Restore on the target.
    if ($ReplaceTarget -and $targetExists -gt 0) {
        Invoke-Sql $TargetServer 'master' "ALTER DATABASE [$TargetDatabase] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;" $TargetCredential | Out-Null
    }
    Invoke-Sql $TargetServer 'master' "RESTORE DATABASE [$TargetDatabase] FROM DISK = N'$backupLiteral' WITH $($options -join ', ');" $TargetCredential | Out-Null
    Write-Output "Restored [$TargetDatabase] on $TargetServer."

    # 4. Verification against the source.
    Invoke-Sql $TargetServer $TargetDatabase "DBCC CHECKDB (N'$TargetDatabase') WITH NO_INFOMSGS, ALL_ERRORMSGS;" $TargetCredential | Out-Null

    $countQuery = @'
SELECT
  (SELECT COUNT(*) FROM __EFMigrationsHistory) AS MigrationRows,
  (SELECT COUNT(*) FROM sys.tables WHERE is_ms_shipped = 0) AS UserTables,
  (SELECT COUNT(*) FROM AspNetUsers) AS Accounts;
'@
    $sourceCounts = (Invoke-Sql $SourceServer $SourceDatabase $countQuery)[-1].Trim()
    $targetCounts = (Invoke-Sql $TargetServer $TargetDatabase $countQuery $TargetCredential)[-1].Trim()
    Write-Output "Source counts (migrations|tables|accounts): $sourceCounts"
    Write-Output "Target counts (migrations|tables|accounts): $targetCounts"
    if ($sourceCounts -ne $targetCounts) { throw 'Target counts do not match the source. Investigate before using the target.' }
}

$authSnippet = if ($null -eq $TargetCredential) { 'Integrated Security=true' } else { "User ID=$($TargetCredential.UserName);Password=<your-password>" }
$connection = "Server=$TargetServer;Database=$TargetDatabase;$authSnippet;Encrypt=true;TrustServerCertificate=true"
Write-Output ''
Write-Output 'Done. Point the API at the new database (no secrets are written by this script):'
Write-Output "  `$env:ConnectionStrings__SocialWorld = '$connection'"
Write-Output '  or: dotnet user-secrets set "ConnectionStrings:SocialWorld" "<connection string above>" --project src\SocialWorld.Api'
if (-not $FreshSchema) {
    Write-Output 'Remember to copy the protected media folder (Media:Root) and Data Protection key directory separately.'
}
