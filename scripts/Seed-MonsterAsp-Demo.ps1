param(
    [switch]$Apply
)
$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot
$project = Join-Path $repoRoot 'tools\EduNation.PublicDemoSeeder\EduNation.PublicDemoSeeder.csproj'

function Convert-SecureStringToPlainText([Security.SecureString]$Value) {
    $pointer = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($Value)
    try { return [Runtime.InteropServices.Marshal]::PtrToStringBSTR($pointer) }
    finally { [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($pointer) }
}

$accountEmails = [ordered]@{
    superadmin = 'superadmin@access.edunation.test'
    owner = 'owner@access.edunation.test'
    admin = 'admin@access.edunation.test'
    coordinator = 'coordinator@access.edunation.test'
    teacher = 'teacher@access.edunation.test'
    student = 'student@access.edunation.test'
    guardian = 'guardian@access.edunation.test'
}
$connectionSecure = Read-Host 'MonsterASP remote connection string for the MAIN database user' -AsSecureString
$accountPasswordSecure = @{}
if ($Apply) {
    Write-Host 'Enter a different strong password for each account. Password input is hidden.'
    foreach ($key in $accountEmails.Keys) {
        $accountPasswordSecure[$key] = Read-Host "Password for $($accountEmails[$key])" -AsSecureString
    }
}

try {
    $env:ASPNETCORE_ENVIRONMENT = 'DemoSeed'
    $env:EDUNATION_DEMO_SEED_CONNECTION = Convert-SecureStringToPlainText $connectionSecure
    if ($Apply) {
        $passwordMap = @{}
        foreach ($key in $accountEmails.Keys) {
            $passwordMap[$key] = Convert-SecureStringToPlainText $accountPasswordSecure[$key]
        }
        $env:EDUNATION_DEMO_ACCOUNT_PASSWORDS_JSON = $passwordMap | ConvertTo-Json -Compress
    }

    $arguments = @()
    if ($Apply) { $arguments += '--apply' }

    Push-Location $repoRoot
    try {
        dotnet run --configuration Release --project $project -- @arguments
        if ($LASTEXITCODE -ne 0) { throw 'Official account provisioning failed.' }
    }
    finally { Pop-Location }
}
finally {
    Remove-Item Env:ASPNETCORE_ENVIRONMENT -ErrorAction SilentlyContinue
    Remove-Item Env:EDUNATION_DEMO_SEED_CONNECTION -ErrorAction SilentlyContinue
    Remove-Item Env:EDUNATION_DEMO_ACCOUNT_PASSWORDS_JSON -ErrorAction SilentlyContinue
    $connectionSecure.Dispose()
    foreach ($securePassword in $accountPasswordSecure.Values) {
        if ($null -ne $securePassword) { $securePassword.Dispose() }
    }
}