[CmdletBinding()]
param(
    [string]$ApiProjectPath = (Join-Path $PSScriptRoot "..\EduNation.API\EduNation.API.csproj")
)

$ErrorActionPreference = "Stop"

if (-not (Test-Path -LiteralPath $ApiProjectPath)) {
    throw "API project not found: $ApiProjectPath"
}

$bytes = New-Object byte[] 48
$rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
try {
    $rng.GetBytes($bytes)
}
finally {
    $rng.Dispose()
}

$bootstrapKey = [Convert]::ToBase64String($bytes)
dotnet user-secrets set "Security:SuperAdminBootstrapKey" $bootstrapKey --project $ApiProjectPath | Out-Null
if ($LASTEXITCODE -ne 0) {
    throw "Could not store the bootstrap key in User Secrets."
}

Write-Host "One-time SuperAdmin bootstrap key created and stored outside the repository."
Write-Host "Use it once in POST /api/bootstrap/superadmin."
Write-Host $bootstrapKey
Write-Host "After creating the first SuperAdmin, remove it with:"
Write-Host "dotnet user-secrets remove Security:SuperAdminBootstrapKey --project $ApiProjectPath"
