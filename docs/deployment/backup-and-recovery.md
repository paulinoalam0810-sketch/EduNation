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

## Encrypted OneDrive offsite copy (local development safeguard)

The offsite workflow stages encrypted backup sets in the signed-in user's OneDrive Personal sync folder. It never copies plaintext SQL backup files to OneDrive.

### Encryption and files

- Each backup is encrypted locally with a fresh random 256-bit AES key using CBC mode and PKCS#7 padding, authenticated with HMAC-SHA256 (encrypt-then-MAC).
- The per-backup encryption and authentication keys are wrapped with the RSA public key of a certificate in the current Windows user's certificate store. Only that certificate's private key can unwrap them.
- Each set contains an encrypted .bak.enc file, an RSA-wrapped .bak.enc.key file, and a .bak.enc.json manifest with non-secret hashes and the certificate thumbprint.
- The script decrypts each newly encrypted backup locally and compares its SHA-256 with the source before staging it. It also hashes the copied encrypted file, wrapped key, and manifest before finalizing their names.
- The OneDrive destination is %OneDrive%\EduNation-Backups. Only encrypted files and metadata are staged there. The newest 30 sets are retained in that sync folder.
- The scheduled job is separate from the local SQL backup: daily at 02:50, after the 02:30 local backup. It runs as the current interactive Windows account and requires that account and OneDrive to be signed in.

### Recovery key — required manual step

The certificate private key must be recoverable if ALAM-PC is lost. Export it once to a password-protected PFX and keep that PFX offline, separately from OneDrive and the PC:

~~~powershell
.\scripts\database-backup\Export-EduNation-RecoveryKey.ps1 -CertificateThumbprint 'CERTIFICATE_THUMBPRINT'
~~~

Enter a strong unique PFX password locally and save it in a password manager. Copy C:\ProgramData\EduNation\Recovery\EduNation-Recovery-Key.pfx to an encrypted removable drive or other offline location. Never store the PFX or its password in the OneDrive backup folder. Without the PFX and its password, encrypted backups cannot be recovered on a replacement computer.

### Install, run, and validate

After the PFX has been exported and copied offline, install the daily offsite task:

~~~powershell
.\scripts\database-backup\Install-Offsite-BackupTask.ps1 -CertificateThumbprint 'CERTIFICATE_THUMBPRINT'
~~~

Run it manually for a first synchronization:

~~~powershell
.\scripts\database-backup\Protect-And-Sync-EduNation.ps1 -CertificateThumbprint 'CERTIFICATE_THUMBPRINT'
~~~

Check the log at C:\ProgramData\EduNation\Logs\offsite-backup.log and Task Scheduler task EduNation-Offsite-Backup. A failure is logged and triggers a Windows session notification. Validate the latest staged copy, decrypt it, and restore it to a temporary SQL database without touching EduNation:

~~~powershell
.\scripts\database-backup\Test-Offsite-Backup.ps1 -CertificateThumbprint 'CERTIFICATE_THUMBPRINT' -RestoreToTemporarySqlDatabase
~~~

Important: a matching local SHA-256 proves that files were copied intact into the OneDrive sync folder; it does not independently prove that Microsoft's cloud has finished uploading them. Confirm OneDrive reports “Up to date” and periodically verify that the files are visible in OneDrive on the web. The scheduler depends on an interactive signed-in Windows session, just like the local task.

## Production requirements and current limitations

The local workflow is a Development safeguard, not a production disaster-recovery solution:

- The local database uses the SIMPLE recovery model. These full backups do not provide point-in-time recovery between daily backups.
- The PC currently has only the C: volume. A backup stored on the same physical disk does not protect against disk failure, theft, ransomware, or loss of the machine.
- An encrypted OneDrive Personal copy is configured for this development PC, but cloud upload completion has not been independently verified by this script. There is no independent backup administrator or second cloud/provider copy.
- The local `.bak` files remain unencrypted on C:. Only the OneDrive-staged copies are encrypted. Production must also protect local backup storage, use a dedicated service identity, enforce access controls, and test key recovery from offline media.
- The local scheduled task runs under the interactive developer account. Production must use a dedicated least-privilege service identity and a scheduler that runs independently of an interactive desktop session.
- For production point-in-time recovery, choose an appropriate recovery model and implement verified transaction-log backups in addition to full and differential backups. SQL Server Express does not include SQL Server Agent, so use an external scheduler or a SQL Server edition/service that supports the required job management.

A production backup policy must define recovery point objective (RPO), recovery time objective (RTO), retention, encryption, offsite replication, monitoring/alerting, and restore-drill frequency before go-live.
