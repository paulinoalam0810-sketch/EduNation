[CmdletBinding()]
param(
    [string]$BaseUrl = 'https://edunation.runasp.net',
    [string]$CredentialsPath = (Join-Path ([Environment]::GetFolderPath('MyDocuments')) 'EduNation-Demo-Access-Credentials.txt')
)

$ErrorActionPreference = 'Stop'
$institutionId = 'd1000000-0000-4000-8000-000000000101'
$expectedRoles = @('superadmin', 'owner', 'admin', 'coordinator', 'teacher', 'student', 'guardian')
$institutionRoles = @('owner', 'admin', 'coordinator', 'teacher', 'student', 'guardian')

if (-not (Test-Path -LiteralPath $CredentialsPath)) {
    throw "The private credential file was not found: $CredentialsPath"
}

$accounts = @{}
foreach ($line in Get-Content -LiteralPath $CredentialsPath) {
    if ($line -match '^\s*(superadmin|owner|admin|coordinator|teacher|student|guardian)\s*\|\s*([^|]+)\s*\|\s*(.+?)\s*$') {
        $role = $Matches[1].Trim().ToLowerInvariant()
        $email = $Matches[2].Trim()
        $password = $Matches[3].Trim()
        if ($accounts.ContainsKey($role)) { throw "Duplicate credential entry for role: $role" }
        if ($email -notmatch '^[^@\s]+@access\.edunation\.test$') {
            throw "The configured email for role '$role' does not use the current access-account domain."
        }
        $accounts[$role] = [pscustomobject]@{ Email = $email; Password = $password }
    }
}

$missing = @($expectedRoles | Where-Object { -not $accounts.ContainsKey($_) })
if ($missing.Count -gt 0 -or $accounts.Count -ne 7) {
    throw "The credential file must contain exactly the seven official roles. Missing roles: $($missing -join ', ')."
}

$base = $BaseUrl.TrimEnd('/')
Write-Host "EduNation production access verification"
Write-Host "Target: $base"
Write-Host "Credentials source: private local file (passwords are never displayed)"
Write-Host ''

$results = [System.Collections.Generic.List[object]]::new()
foreach ($role in $expectedRoles) {
    $account = $accounts[$role]
    $body = @{
        email = $account.Email
        password = $account.Password
    }
    $headers = @{ Accept = 'application/json' }

    if ($institutionRoles -contains $role) {
        $body.institutionId = $institutionId
        $headers['X-Institution-Id'] = $institutionId
    }

    $statusCode = 0
    $state = 'Failed'
    try {
        $response = Invoke-WebRequest -UseBasicParsing -Proxy $null -Uri "$base/api/auth/login" -Method Post -Headers $headers -ContentType 'application/json' -Body ($body | ConvertTo-Json -Compress) -TimeoutSec 30
        $statusCode = [int]$response.StatusCode
        $payload = $response.Content | ConvertFrom-Json

        if ($statusCode -eq 200) {
            if ($payload.requiresMfa -eq $true) {
                $state = 'Password accepted; MFA required (second factor not yet verified)'
            }
            elseif ($payload.requiresMfaSetup -eq $true) {
                $state = 'Password accepted; MFA enrollment required'
            }
            elseif (-not [string]::IsNullOrWhiteSpace([string]$payload.token)) {
                $meHeaders = @{ Accept = 'application/json'; Authorization = "Bearer $([string]$payload.token)" }
                if ($institutionRoles -contains $role) { $meHeaders['X-Institution-Id'] = $institutionId }
                $meResponse = Invoke-WebRequest -UseBasicParsing -Proxy $null -Uri "$base/api/auth/me" -Method Get -Headers $meHeaders -TimeoutSec 20
                $me = $meResponse.Content | ConvertFrom-Json
                $expectedRole = switch ($role) {
                    'student' { 'Student' }
                    'guardian' { 'Guardian' }
                    'teacher' { 'Teacher' }
                    'coordinator' { 'Coordinator' }
                    'admin' { 'Admin' }
                    'owner' { 'Owner' }
                    'superadmin' { 'SuperAdmin' }
                }
                $roleClaims = @($me.roles | ForEach-Object { [string]$_ })
                if ([int]$meResponse.StatusCode -eq 200 -and $roleClaims -contains $expectedRole -and $me.institutionId -eq $institutionId) {
                    $state = 'Authenticated; /me role and institution verified'
                }
                elseif ($role -eq 'superadmin' -and [int]$meResponse.StatusCode -eq 200 -and $roleClaims -contains 'SuperAdmin') {
                    $state = 'Authenticated; /me SuperAdmin role verified'
                }
                else {
                    $state = 'Token issued, but /me role or institution validation failed'
                }
            }
            elseif ($payload.requiresInstitutionSelection -eq $true) {
                $state = 'Password accepted; institution selection required'
            }
            else {
                $state = 'HTTP 200; unexpected authentication response'
            }
        }
    }
    catch {
        $exceptionResponse = $_.Exception.Response
        if ($exceptionResponse) {
            try { $statusCode = [int]$exceptionResponse.StatusCode } catch { $statusCode = 0 }
        }
        if ($statusCode -eq 429) {
            $state = 'Rate limited; stop and retry later'
        }
        elseif ($statusCode -eq 401) {
            $state = 'Credentials or account access rejected'
        }
        elseif ($statusCode -eq 403) {
            $state = 'Institution access forbidden'
        }
        else {
            $state = 'Request failed; inspect server availability'
        }
    }
    finally {
        $body.Clear()
    }

    $results.Add([pscustomobject]@{
        Role = $role
        Email = $account.Email
        Http = if ($statusCode -eq 0) { '—' } else { [string]$statusCode }
        Result = $state
    })

    if ($state -eq 'Rate limited; stop and retry later') {
        Write-Warning 'Authentication rate limit reached. Remaining accounts were not attempted.'
        break
    }

    Start-Sleep -Seconds 3
}

$results | Format-Table -AutoSize
$failed = @($results | Where-Object { $_.Result -match 'rejected|forbidden|failed|unexpected' })
$mfaPending = @($results | Where-Object { $_.Result -match 'MFA required|MFA enrollment required' })
$authenticated = @($results | Where-Object { $_.Result -match '^Authenticated;' })
Write-Host ''
Write-Host ("Checked: {0}; fully authenticated: {1}; MFA pending: {2}; errors: {3}" -f $results.Count, $authenticated.Count, $mfaPending.Count, $failed.Count)
if ($failed.Count -gt 0 -or $results.Count -ne 7) { exit 1 }
if ($mfaPending.Count -gt 0) {
    Write-Warning 'Credentials are accepted, but the MFA-protected accounts are not fully authenticated.'
    exit 2
}
exit 0
