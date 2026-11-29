$ErrorActionPreference = 'Stop'

$previousEnvironment = $env:ASPNETCORE_ENVIRONMENT
$env:ASPNETCORE_ENVIRONMENT = 'Development'

$repositoryRoot = Split-Path -Parent $PSScriptRoot
$seederProject = Join-Path $repositoryRoot 'tools\EduNation.TestDataSeeder\EduNation.TestDataSeeder.csproj'
$webDirectory = Join-Path $repositoryRoot 'EduNation.Web'

$testExitCode = 1
$cleanupExitCode = 0

Push-Location $webDirectory
try {
    Write-Host 'Resetting MFA only for the three local administrative demo accounts...'
    & dotnet run --project $seederProject -- --reset-demo-mfa
    if ($LASTEXITCODE -ne 0) {
        throw 'Could not prepare the local administrative demo accounts.'
    }

    Write-Host 'Running the real Brave MFA onboarding and login tests...'
    & npx playwright test tests/e2e/administrative-mfa.spec.ts --project=brave
    $testExitCode = $LASTEXITCODE
}
catch {
    Write-Error $_
    $testExitCode = 1
}
finally {
    Write-Host 'Restoring the three local demo accounts to their initial MFA setup state...'
    & dotnet run --project $seederProject -- --reset-demo-mfa
    $cleanupExitCode = $LASTEXITCODE

    Pop-Location
    if ($null -eq $previousEnvironment) {
        Remove-Item Env:ASPNETCORE_ENVIRONMENT -ErrorAction SilentlyContinue
    }
    else {
        $env:ASPNETCORE_ENVIRONMENT = $previousEnvironment
    }
}

if ($testExitCode -ne 0) { exit $testExitCode }
if ($cleanupExitCode -ne 0) { exit $cleanupExitCode }
exit 0
