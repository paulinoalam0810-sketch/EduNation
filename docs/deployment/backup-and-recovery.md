# EduNation database backup and recovery

## Local Development backup

The local SQL Server Express instance does not have SQL Server Agent enabled. The repository therefore includes a Windows Task Scheduler workflow.

### What the backup job does

- Creates a full backup of the `EduNation` database every day at 02:30 local time.
- Writes backups to `C:\ProgramData\EduNation\Backups`.
- Uses SQL Server `CHECKSUM` during backup and runs `RESTORE VERIFYONLY WITH CHECKSUM` before considering a backup successful.
- Records the backup file size and SHA-256 hash in `C:\ProgramData\EduNation\Logs\database-backup.log`.
- Keeps the newest 14 successful full backup files and removes older files only after the new backup has passed verification.
- Grants the SQL Server Express service identity Modify access to the backup directory. The current Windows account, SYSTEM, and local Administrators receive the required access; inherited permissions are disabled on the backup and log directories.

### Install or update the scheduled task

Run PowerShell from the repository root:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\database-backup\Install-BackupTask.ps1
```

The default task is `EduNation-Daily-Database-Backup`, scheduled daily at 02:30. A different time can be supplied in 24-hour format:

```powershell
.\scripts\database-backup\Install-BackupTask.ps1 -ScheduleTime '03:15'
```

The task uses the current Windows account with an interactive logon token and does not store its password. **That account must be signed in for the task to run.** If the PC is asleep or unavailable at the scheduled time, `StartWhenAvailable` allows Task Scheduler to run the missed job when the PC becomes available and the user is signed in. The task is allowed to run on battery.

The installer copies the version-controlled backup script to `C:\ProgramData\EduNation\Backup-EduNation.ps1`. Re-run the installer after changing the repository script so the installed copy is refreshed.

### Check backup status

- Scheduled task: `EduNation-Daily-Database-Backup`
- Backup directory: `C:\ProgramData\EduNation\Backups`
- Log: `C:\ProgramData\EduNation\Logs\database-backup.log`

PowerShell checks:

```powershell
Get-ScheduledTask -TaskName 'EduNation-Daily-Database-Backup'
Get-ScheduledTaskInfo -TaskName 'EduNation-Daily-Database-Backup'
Get-Content 'C:\ProgramData\EduNation\Logs\database-backup.log' -Tail 30
```

A successful task run has `LastTaskResult = 0`. The log must contain the successful verification and completion entries.

### Run a backup manually

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File C:\ProgramData\EduNation\Backup-EduNation.ps1
```

## Restore validation drill

Never test recovery by restoring over the live `EduNation` database.

Use the included script to restore a backup into a uniquely named temporary database, run `DBCC CHECKDB`, report the recovered user-table count, and remove the temporary database:

```powershell
.\scripts\database-backup\Test-Restore-EduNation.ps1 -BackupFile 'C:\ProgramData\EduNation\Backups\EduNation_FULL_YYYYMMDD_HHMMSS.bak'
```

The script does not overwrite the source database. It removes only the temporary validation database it created. Run this drill periodically and after changing the backup process.

## Production requirements and current limitations

The local workflow is a Development safeguard, not a production disaster-recovery solution:

- The local database uses the SIMPLE recovery model. These full backups do not provide point-in-time recovery between daily backups.
- The PC currently has only the C: volume. A backup stored on the same physical disk does not protect against disk failure, theft, ransomware, or loss of the machine.
- No offsite/cloud copy or independent backup administrator is configured yet.
- Backup files are not encrypted by this workflow. Production backups must be encrypted and stored separately from the database host, with access controls and a tested key-recovery process.
- The local scheduled task runs under the interactive developer account. Production must use a dedicated least-privilege service identity and a scheduler that runs independently of an interactive desktop session.
- For production point-in-time recovery, choose an appropriate recovery model and implement verified transaction-log backups in addition to full and differential backups. SQL Server Express does not include SQL Server Agent, so use an external scheduler or a SQL Server edition/service that supports the required job management.

A production backup policy must define recovery point objective (RPO), recovery time objective (RTO), retention, encryption, offsite replication, monitoring/alerting, and restore-drill frequency before go-live.
