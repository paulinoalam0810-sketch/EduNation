[CmdletBinding()]
param(
    [Parameter(Mandatory=$true)][string]$CertificateThumbprint,
    [string]$TaskName='EduNation-Offsite-Backup',
    [string]$ScheduleTime='02:50',
    [int]$RetentionCount=30
)
$ErrorActionPreference='Stop'
$sourceScript=Join-Path $PSScriptRoot 'Protect-And-Sync-EduNation.ps1'
$installRoot='C:\ProgramData\EduNation'
$installedScript=Join-Path $installRoot 'Protect-And-Sync-EduNation.ps1'
if(-not(Test-Path -LiteralPath $sourceScript)){throw "Missing script: $sourceScript"}
if(-not(Test-Path 'Cert:\CurrentUser\My')){throw 'CurrentUser certificate store unavailable.'}
$cert=Get-ChildItem Cert:\CurrentUser\My | Where-Object {$_.Thumbprint -eq ($CertificateThumbprint -replace '\s','') -and $_.HasPrivateKey} | Select-Object -First 1
if(-not $cert){throw 'The specified encryption certificate with private key is not installed for this Windows account.'}
Copy-Item -LiteralPath $sourceScript -Destination $installedScript -Force
$identity=[Security.Principal.WindowsIdentity]::GetCurrent().Name
& icacls.exe $installedScript /inheritance:r /grant:r ($identity+':F') 'NT AUTHORITY\SYSTEM:F' 'BUILTIN\Administrators:F' | Out-Null
if($LASTEXITCODE -ne 0){throw 'Could not secure the installed offsite script.'}
$ps=Join-Path $env:WINDIR 'System32\WindowsPowerShell\v1.0\powershell.exe'
$start=[datetime]::ParseExact($ScheduleTime,'HH:mm',[Globalization.CultureInfo]::InvariantCulture)
$boundary=(Get-Date).Date.AddDays(1).Add($start.TimeOfDay).ToString('s')
$sid=[Security.Principal.WindowsIdentity]::GetCurrent().User.Value
$cmd=[Security.SecurityElement]::Escape($ps)
$args=[Security.SecurityElement]::Escape('-NoProfile -NonInteractive -ExecutionPolicy Bypass -File "'+$installedScript+'" -CertificateThumbprint "'+$cert.Thumbprint+'" -RetentionCount '+$RetentionCount)
$xml=@"
<?xml version="1.0" encoding="UTF-16"?>
<Task version="1.2" xmlns="http://schemas.microsoft.com/windows/2004/02/mit/task">
 <RegistrationInfo><Description>Encrypts EduNation SQL backups locally and stages verified ciphertext in the OneDrive sync folder.</Description></RegistrationInfo>
 <Triggers><CalendarTrigger><StartBoundary>$boundary</StartBoundary><Enabled>true</Enabled><ScheduleByDay><DaysInterval>1</DaysInterval></ScheduleByDay></CalendarTrigger></Triggers>
 <Principals><Principal id="Author"><UserId>$sid</UserId><LogonType>InteractiveToken</LogonType><RunLevel>LeastPrivilege</RunLevel></Principal></Principals>
 <Settings><MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy><DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries><StopIfGoingOnBatteries>false</StopIfGoingOnBatteries><StartWhenAvailable>true</StartWhenAvailable><ExecutionTimeLimit>PT2H</ExecutionTimeLimit><Enabled>true</Enabled><AllowStartOnDemand>true</AllowStartOnDemand><WakeToRun>false</WakeToRun></Settings>
 <Actions Context="Author"><Exec><Command>$cmd</Command><Arguments>$args</Arguments></Exec></Actions>
</Task>
"@
$temp=Join-Path $env:TEMP ($TaskName+'.xml')
[IO.File]::WriteAllText($temp,$xml,[Text.Encoding]::Unicode)
try { & schtasks.exe /Create /TN $TaskName /XML $temp /F; if($LASTEXITCODE -ne 0){throw 'Task Scheduler registration failed.'} }
finally {Remove-Item $temp -Force -ErrorAction SilentlyContinue}
Write-Output "Installed '$TaskName' daily at $ScheduleTime for $identity."
Write-Output "Certificate thumbprint: $($cert.Thumbprint)"
Write-Output 'Task requires this Windows account to be signed in, matching the existing local-backup task and OneDrive session.'
