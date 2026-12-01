param(
    [switch]$Apply
)
$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot
$project = Join-Path $repoRoot 'tools\EduNation.PublicDemoSeeder\EduNation.PublicDemoSeeder.csproj'

function Convert-SecureStringToPlainText([Security.SecureString]$Value) {
    $pointer = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($Value)
    try {
        return [Runtime.InteropServices.Marshal]::PtrToStringBSTR($pointer)
    }
    finally {
        [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($pointer)
    }
}

$connectionSecure = Read-Host 'MonsterASP remote connection string for the MAIN database user' -AsSecureString
$viewerPasswordSecure = $null
$adminPasswordSecure = $null
if ($Apply) {
    $viewerPasswordSecure = Read-Host 'Password to share with public demo visitors' -AsSecureString
    $adminPasswordSecure = Read-Host 'PRIVATE password for Owner, Coordinator and SuperAdmin accounts (do not share)' -AsSecureString
}

try {
    $env:ASPNETCORE_ENVIRONMENT = 'DemoSeed'
    $env:EDUNATION_DEMO_SEED_CONNECTION = Convert-SecureStringToPlainText $connectionSecure
    if ($Apply) {
        $env:EDUNATION_DEMO_VIEWER_PASSWORD = Convert-SecureStringToPlainText $viewerPasswordSecure
        $env:EDUNATION_DEMO_ADMIN_PASSWORD = Convert-SecureStringToPlainText $adminPasswordSecure
    }

    $arguments = @()
    if ($Apply) { $arguments += '--apply' }

    Push-Location $repoRoot
    try {
        dotnet run --configuration Release --project $project -- @arguments
        if ($LASTEXITCODE -ne 0) { throw 'Public demo seeding failed.' }
    }
    finally {
        Pop-Location
    }
}
finally {
    Remove-Item Env:ASPNETCORE_ENVIRONMENT -ErrorAction SilentlyContinue
    Remove-Item Env:EDUNATION_DEMO_SEED_CONNECTION -ErrorAction SilentlyContinue
    Remove-Item Env:EDUNATION_DEMO_VIEWER_PASSWORD -ErrorAction SilentlyContinue
    Remove-Item Env:EDUNATION_DEMO_ADMIN_PASSWORD -ErrorAction SilentlyContinue
    $connectionSecure.Dispose()
    if ($null -ne $viewerPasswordSecure) { $viewerPasswordSecure.Dispose() }
    if ($null -ne $adminPasswordSecure) { $adminPasswordSecure.Dispose() }
}
