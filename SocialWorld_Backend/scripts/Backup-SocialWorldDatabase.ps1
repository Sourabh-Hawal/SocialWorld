[CmdletBinding(SupportsShouldProcess)]
param(
    [Parameter(Mandatory)] [string]$Server,
    [string]$Database = 'SocialWorldDb',
    [Parameter(Mandatory)] [string]$BackupPath
)

$ErrorActionPreference = 'Stop'
if ($Database -notmatch '^[A-Za-z0-9_]+$') { throw 'Database must contain only letters, numbers and underscores.' }
$resolvedBackup = [IO.Path]::GetFullPath($BackupPath)
$parent = Split-Path -Parent $resolvedBackup
if (-not (Test-Path -LiteralPath $parent -PathType Container)) { throw "Backup directory does not exist: $parent" }
if ([IO.Path]::GetExtension($resolvedBackup) -ne '.bak') { throw 'BackupPath must use the .bak extension.' }
if (-not (Get-Command sqlcmd -ErrorAction SilentlyContinue)) { throw 'sqlcmd is required for the backup rehearsal.' }

$databaseIdentifier = $Database.Replace(']', ']]')
$backupLiteral = $resolvedBackup.Replace("'", "''")
$query = "BACKUP DATABASE [$databaseIdentifier] TO DISK = N'$backupLiteral' WITH COPY_ONLY, INIT, CHECKSUM, STATS = 10;"
if ($PSCmdlet.ShouldProcess("$Server/$Database", "Create a COPY_ONLY backup at $resolvedBackup")) {
    & sqlcmd -S $Server -E -C -d master -b -Q $query
    if ($LASTEXITCODE -ne 0) { throw "sqlcmd backup failed with exit code $LASTEXITCODE." }
    if (-not (Test-Path -LiteralPath $resolvedBackup -PathType Leaf)) { throw 'sqlcmd reported success but no backup file was created.' }
    Write-Output "Backup created at $resolvedBackup. Verify and restore it only into an isolated rehearsal database."
}
