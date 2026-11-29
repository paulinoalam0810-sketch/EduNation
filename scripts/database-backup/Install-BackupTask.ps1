# Installs a daily Windows Task Scheduler job for EduNation SQL Server Express backups.
[CmdletBinding()]
param(
    [string]$TaskName = 'EduNation-Daily-Database-Backup',
    [string]$ScheduleTime = '02:30'
)

$ErrorActionPreference = 'Stop'
$identity = [Security.Principal.WindowsIdentity]::GetCurrent().Name
$sourceScript = Join-Path $PSScriptRoot 'Backup-EduNation.ps1'
$installRoot = 'C:\ProgramData\EduNation'
$backupDirectory = Join-Path $installRoot 'Backups'
$logDirectory = Join-Path $installRoot 'Logs'
$installedScript = Join-Path $installRoot 'Backup-EduNation.ps1'

if (-not (Test-Path -LiteralPath $sourceScript)) {
    throw "Backup script not found: $sourceScript"
}

foreach ($directory in @($backupDirectory, $logDirectory)) {
    $null = New-Item -ItemType Directory -Path $directory -Force
}

& icacls.exe $backupDirectory /inheritance:r /grant:r ("{0}:(OI)(CI)F" -f $identity) 'NT AUTHORITY\SYSTEM:(OI)(CI)F' 'BUILTIN\Administrators:(OI)(CI)F' 'NT SERVICE\MSSQL$SQLEXPRESS:(OI)(CI)M'
if ($LASTEXITCODE -ne 0) { throw 'Could not set restrictive backup-directory permissions.' }

& icacls.exe $logDirectory /inheritance:r /grant:r ("{0}:(OI)(CI)F" -f $identity) 'NT AUTHORITY\SYSTEM:(OI)(CI)F' 'BUILTIN\Administrators:(OI)(CI)F'
if ($LASTEXITCODE -ne 0) { throw 'Could not set restrictive backup-log permissions.' }

Copy-Item -LiteralPath $sourceScript -Destination $installedScript -Force
& icacls.exe $installedScript /inheritance:r /grant:r ("{0}:F" -f $identity) 'NT AUTHORITY\SYSTEM:F' 'BUILTIN\Administrators:F'
if ($LASTEXITCODE -ne 0) { throw 'Could not set backup-script permissions.' }

$windowsPowerShell = Join-Path $env:WINDIR 'System32\WindowsPowerShell\v1.0\powershell.exe'
$startTime = [datetime]::ParseExact($ScheduleTime, 'HH:mm', [Globalization.CultureInfo]::InvariantCulture)
$startBoundary = (Get-Date).Date.AddDays(1).Add($startTime.TimeOfDay).ToString('s')
$userSid = [Security.Principal.WindowsIdentity]::GetCurrent().User.Value
$xmlCommand = [Security.SecurityElement]::Escape($windowsPowerShell)
$xmlArguments = [Security.SecurityElement]::Escape('-NoProfile -NonInteractive -ExecutionPolicy Bypass -File "' + $installedScript + '"')
$taskXml = @"
<?xml version="1.0" encoding="UTF-16"?>
<Task version="1.2" xmlns="http://schemas.microsoft.com/windows/2004/02/mit/task">
  <RegistrationInfo><Description>Creates and verifies a daily full backup of the local EduNation SQL Server database; retains the newest 14 backups.</Description></RegistrationInfo>
  <Triggers>
    <CalendarTrigger>
      <StartBoundary>$startBoundary</StartBoundary>
      <Enabled>true</Enabled>
      <ScheduleByDay><DaysInterval>1</DaysInterval></ScheduleByDay>
    </CalendarTrigger>
  </Triggers>
  <Principals>
    <Principal id="Author">
      <UserId>$userSid</UserId>
      <LogonType>InteractiveToken</LogonType>
      <RunLevel>LeastPrivilege</RunLevel>
    </Principal>
  </Principals>
  <Settings>
    <MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy>
    <DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>
    <StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>
    <StartWhenAvailable>true</StartWhenAvailable>
    <ExecutionTimeLimit>PT2H</ExecutionTimeLimit>
    <Enabled>true</Enabled>
    <AllowStartOnDemand>true</AllowStartOnDemand>
    <WakeToRun>false</WakeToRun>
  </Settings>
  <Actions Context="Author">
    <Exec>
      <Command>$xmlCommand</Command>
      <Arguments>$xmlArguments</Arguments>
    </Exec>
  </Actions>
</Task>
"@
$taskXmlPath = Join-Path $env:TEMP ($TaskName + '.xml')
[System.IO.File]::WriteAllText($taskXmlPath, $taskXml, [System.Text.Encoding]::Unicode)
try {
    & schtasks.exe /Create /TN $TaskName /XML $taskXmlPath /F
    if ($LASTEXITCODE -ne 0) {
        throw 'Could not register the daily backup task in Windows Task Scheduler.'
    }
}
finally {
    Remove-Item -LiteralPath $taskXmlPath -Force -ErrorAction SilentlyContinue
}

Write-Output "Installed task '$TaskName' for $identity at $ScheduleTime every day."
Write-Output "Backup directory: $backupDirectory"
Write-Output "Log file: $(Join-Path $logDirectory 'database-backup.log')"
Write-Output 'The task runs as the current Windows account while that account is signed in; no Windows password is stored.'
