# Restores a selected EduNation backup to a uniquely named temporary database,
# runs DBCC CHECKDB, reports the recovered user-table count, and removes the test database.
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [ValidateScript({ Test-Path -LiteralPath $_ -PathType Leaf })]
    [string]$BackupFile,

    [string]$ServerInstance = '.\SQLEXPRESS'
)

$ErrorActionPreference = 'Stop'
Import-Module SQLPS -DisableNameChecking

$BackupFile = (Resolve-Path -LiteralPath $BackupFile).Path
$escapedBackupFile = $BackupFile.Replace("'", "''")
$timestamp = Get-Date -Format 'yyyyMMdd_HHmmss'
$validationDatabase = "EduNation_RestoreCheck_$timestamp"
$created = $false

try {
    $fileList = @(Invoke-Sqlcmd -ServerInstance $ServerInstance -Database master -Query "RESTORE FILELISTONLY FROM DISK = N'$escapedBackupFile'" -QueryTimeout 0)
    if ($fileList.Count -eq 0) {
        throw 'The backup does not contain any database files.'
    }

    $dataPathResult = Invoke-Sqlcmd -ServerInstance $ServerInstance -Database master -Query "SELECT CAST(SERVERPROPERTY('InstanceDefaultDataPath') AS nvarchar(4000)) AS DataPath"
    $dataDirectory = $dataPathResult.DataPath
    if ([string]::IsNullOrWhiteSpace($dataDirectory)) {
        throw 'Could not determine the SQL Server default data directory.'
    }

    $moveClauses = @()
    $dataIndex = 0
    $logIndex = 0
    foreach ($file in $fileList) {
        $logicalName = ([string]$file.LogicalName).Replace("'", "''")
        switch ([string]$file.Type) {
            'D' {
                $extension = if ($dataIndex -eq 0) { '.mdf' } else { ".ndf" }
                $dataIndex++
                $destination = Join-Path $dataDirectory ($validationDatabase + '_data' + $dataIndex + $extension)
            }
            'L' {
                $logIndex++
                $destination = Join-Path $dataDirectory ($validationDatabase + '_log' + $logIndex + '.ldf')
            }
            default {
                throw ("Unsupported SQL backup file type '{0}' for logical file '{1}'. Review FILELISTONLY before restoring." -f $file.Type, $file.LogicalName)
            }
        }
        $escapedDestination = $destination.Replace("'", "''")
        $moveClauses += "MOVE N'$logicalName' TO N'$escapedDestination'"
    }

    $existing = Invoke-Sqlcmd -ServerInstance $ServerInstance -Database master -Query "SELECT DB_ID(N'$validationDatabase') AS DatabaseId"
    if ($existing.DatabaseId -ne [DBNull]::Value) {
        throw "Temporary validation database already exists: $validationDatabase"
    }

    $moveSql = $moveClauses -join ', '
    $restoreSql = "RESTORE DATABASE [$validationDatabase] FROM DISK = N'$escapedBackupFile' WITH $moveSql, CHECKSUM, RECOVERY, STATS = 10;"
    Write-Output "Restoring '$BackupFile' into temporary database '$validationDatabase'."
    $created = $true
    Invoke-Sqlcmd -ServerInstance $ServerInstance -Database master -Query $restoreSql -QueryTimeout 0

    Invoke-Sqlcmd -ServerInstance $ServerInstance -Database master -Query "DBCC CHECKDB (N'$validationDatabase') WITH NO_INFOMSGS, ALL_ERRORMSGS;" -QueryTimeout 0
    $tableResult = Invoke-Sqlcmd -ServerInstance $ServerInstance -Database $validationDatabase -Query "SELECT COUNT(*) AS UserTableCount FROM sys.tables WHERE is_ms_shipped = 0"
    $tableCount = [int]$tableResult.UserTableCount

    Write-Output 'RESTORE VALIDATION SUCCEEDED.'
    Write-Output ("Database: {0}; User tables: {1}; DBCC CHECKDB: clean." -f $validationDatabase, $tableCount)
}
finally {
    if ($created) {
        $stillExists = Invoke-Sqlcmd -ServerInstance $ServerInstance -Database master -Query "SELECT DB_ID(N'$validationDatabase') AS DatabaseId"
        if ($stillExists.DatabaseId -ne [DBNull]::Value) {
            Invoke-Sqlcmd -ServerInstance $ServerInstance -Database master -Query "ALTER DATABASE [$validationDatabase] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [$validationDatabase];"
            Write-Output "Temporary database '$validationDatabase' was removed."
        }
    }
}
