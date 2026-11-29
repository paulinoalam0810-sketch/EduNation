# Full backup for the local EduNation SQL Server Express database.
# SQL Server writes the .bak file using its service identity.
[CmdletBinding()]
param(
    [string]$ServerInstance = '.\SQLEXPRESS',
    [string]$Database = 'EduNation',
    [string]$BackupDirectory = 'C:\ProgramData\EduNation\Backups',
    [string]$LogDirectory = 'C:\ProgramData\EduNation\Logs',
    [int]$RetentionCount = 14
)

$ErrorActionPreference = 'Stop'
$null = New-Item -ItemType Directory -Path $BackupDirectory -Force
$null = New-Item -ItemType Directory -Path $LogDirectory -Force
$logFile = Join-Path $LogDirectory 'database-backup.log'
$timestamp = Get-Date -Format 'yyyyMMdd_HHmmss'
$backupFile = Join-Path $BackupDirectory ("{0}_FULL_{1}.bak" -f $Database, $timestamp)

function Write-BackupLog([string]$Message) {
    $line = '[{0}] {1}' -f (Get-Date -Format 'yyyy-MM-dd HH:mm:ss'), $Message
    Add-Content -Path $logFile -Value $line
    Write-Output $line
}

try {
    Import-Module SQLPS -DisableNameChecking
    if ($Database -notmatch '^[A-Za-z0-9_]+$') {
        throw 'Database name contains unsupported characters.'
    }

    $escapedBackupFile = $backupFile.Replace("'", "''")
    $query = @"
BACKUP DATABASE [$Database]
TO DISK = N'$escapedBackupFile'
WITH INIT, CHECKSUM, STATS = 10;

RESTORE VERIFYONLY
FROM DISK = N'$escapedBackupFile'
WITH CHECKSUM;
"@

    Write-BackupLog ("Starting full backup of {0} on {1}." -f $Database, $ServerInstance)
    Invoke-Sqlcmd -ServerInstance $ServerInstance -Database master -Query $query -QueryTimeout 0 -ErrorAction Stop

    if (-not (Test-Path -LiteralPath $backupFile)) {
        throw 'SQL Server reported success but the backup file was not found.'
    }
    $file = Get-Item -LiteralPath $backupFile
    if ($file.Length -le 0) {
        throw 'Backup file is empty.'
    }

    $hash = (Get-FileHash -LiteralPath $backupFile -Algorithm SHA256).Hash
    Write-BackupLog ("Backup verified. File={0}; SizeBytes={1}; SHA256={2}" -f $backupFile, $file.Length, $hash)

    Get-ChildItem -LiteralPath $BackupDirectory -Filter ("{0}_FULL_*.bak" -f $Database) -File |
        Sort-Object LastWriteTime -Descending |
        Select-Object -Skip $RetentionCount |
        Remove-Item -Force

    Write-BackupLog ("Backup completed successfully. Retention keeps the newest {0} full backups." -f $RetentionCount)
    exit 0
}
catch {
    Write-BackupLog ("BACKUP FAILED: {0}" -f $_.Exception.Message)
    exit 1
}
