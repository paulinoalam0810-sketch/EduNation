[CmdletBinding()]
param(
    [string]$BaseUrl = 'https://edunation.runasp.net',
    [string]$CredentialsPath = (Join-Path ([Environment]::GetFolderPath('MyDocuments')) 'EduNation-Demo-Access-Credentials.txt'),
    [string]$Reason = 'Teacher reported loss of access to the registered authenticator.'
)
$ErrorActionPreference = 'Stop'
$base = $BaseUrl.TrimEnd('/')
$institutionId = 'd1000000-0000-4000-8000-000000000101'
$vault = Join-Path $env:LOCALAPPDATA 'EduNation-MFA\edunation-mfa.ps1'
$accounts = @{}
foreach ($line in Get-Content -LiteralPath $CredentialsPath) {
    if ($line -match '^\s*(superadmin|teacher)\s*\|\s*([^|]+)\s*\|\s*(.+?)\s*$') {
        $accounts[$Matches[1].ToLowerInvariant()] = @{ Email = $Matches[2].Trim(); Password = $Matches[3].Trim() }
    }
}
if (!$accounts.ContainsKey('superadmin') -or !$accounts.ContainsKey('teacher')) { throw 'SuperAdmin and Teacher credentials are required.' }
if (!(Test-Path -LiteralPath $vault)) { throw 'Encrypted MFA vault helper is missing.' }
if ($Reason.Trim().Length -lt 10 -or $Reason.Trim().Length -gt 500) { throw 'An audit reason of 10 to 500 characters is required.' }
function Post-Json([string]$path, [hashtable]$body, [hashtable]$headers) {
    Invoke-RestMethod -UseBasicParsing -Proxy $null -Uri "$base$path" -Method Post -Headers $headers -ContentType 'application/json' -Body ($body | ConvertTo-Json -Compress) -TimeoutSec 30
}
function Get-Code([string]$alias) {
    $value = (& powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -File $vault -Action Code -Name $alias 2>$null | Out-String).Trim()
    if ($value -notmatch '^\d{6}$') { throw "Could not generate current TOTP for $alias." }
    return $value
}
function Save-Encrypted([string]$alias, [string]$value) {
    $env:EDUNATION_SECRET_INPUT = $value
    try {
        $null = & powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -File $vault -Action SetSecret -Name $alias 2>$null
        if ($LASTEXITCODE -ne 0) { throw "Encrypted vault save failed for $alias." }
    } finally { Remove-Item Env:EDUNATION_SECRET_INPUT -ErrorAction SilentlyContinue }
}
$superAdmin = $accounts['superadmin']
$teacher = $accounts['teacher']
try {
    Write-Host 'Authenticating SuperAdmin with its existing MFA...'
    $rootLogin = Post-Json '/api/auth/login' @{ email = $superAdmin.Email; password = $superAdmin.Password; twoFactorCode = (Get-Code 'superadmin') } @{ Accept = 'application/json' }
    if (!$rootLogin.token) { throw 'SuperAdmin global login did not issue an unscoped session.' }
    $adminHeaders = @{ Accept = 'application/json'; Authorization = "Bearer $($rootLogin.token)" }
    Write-Host 'Requesting the audited Teacher-only MFA reset...'
    $reset = Post-Json '/api/superadmin/mfa/teacher-reset' @{ institutionId = $institutionId; email = $teacher.Email; reason = $Reason } $adminHeaders
    if ($reset.requiresMfaSetup -ne $true) { throw 'The administrative reset response was not confirmed.' }
    $tenantHeaders = @{ Accept = 'application/json'; 'X-Institution-Id' = $institutionId }
    Write-Host 'Verifying Teacher password and required enrollment state...'
    $loginState = Post-Json '/api/auth/login' @{ email = $teacher.Email; password = $teacher.Password; institutionId = $institutionId } $tenantHeaders
    if ($loginState.requiresMfaSetup -ne $true) { throw 'Teacher did not enter the expected MFA enrollment state.' }
    Write-Host 'Creating a new Teacher authenticator...'
    $setup = Post-Json '/api/auth/mfa/setup' @{ email = $teacher.Email; password = $teacher.Password } $tenantHeaders
    $sharedKey = [string]$setup.sharedKey
    if (!$sharedKey) { throw 'Teacher MFA setup returned no authenticator key.' }
    Save-Encrypted 'teacher' $sharedKey
    $sharedKey = $null
    $enabled = Post-Json '/api/auth/mfa/enable' @{ email = $teacher.Email; password = $teacher.Password; code = (Get-Code 'teacher') } $tenantHeaders
    $recovery = ConvertTo-Json -InputObject @($enabled.recoveryCodes) -Compress
    if (!$recovery -or $recovery -eq '[]') { throw 'Teacher recovery codes were not returned.' }
    Save-Encrypted 'recovery-teacher' $recovery
    $recovery = $null
    Write-Host 'Verifying Teacher MFA login and institution-scoped profile...'
    Start-Sleep -Seconds 2
    $session = Post-Json '/api/auth/login' @{ email = $teacher.Email; password = $teacher.Password; institutionId = $institutionId; twoFactorCode = (Get-Code 'teacher') } $tenantHeaders
    if (!$session.token) { throw 'Teacher MFA login did not issue a session.' }
    $meHeaders = @{ Accept = 'application/json'; Authorization = "Bearer $($session.token)"; 'X-Institution-Id' = $institutionId }
    $me = Invoke-RestMethod -UseBasicParsing -Proxy $null -Uri "$base/api/auth/me" -Headers $meHeaders -TimeoutSec 20
    $profileInstitutionId = [string]$me.activeInstitutionId
    if ([string]::IsNullOrWhiteSpace($profileInstitutionId)) { $profileInstitutionId = [string]$me.institutionId }
    if ($profileInstitutionId -ne $institutionId -or @($me.roles | Where-Object { $_ -eq 'Teacher' }).Count -lt 1) { throw 'Teacher /me role or institution verification failed.' }
    Write-Host 'SUCCESS: Teacher MFA reset, re-enrollment, encrypted recovery storage and production login verified.'
} finally { $superAdmin.Password = $null; $teacher.Password = $null }
