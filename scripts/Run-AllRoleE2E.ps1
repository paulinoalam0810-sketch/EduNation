$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot
$webDirectory = Join-Path $repoRoot 'EduNation.Web'
$apiProject = Join-Path $repoRoot 'EduNation.API\EduNation.API.csproj'
$infrastructureProject = Join-Path $repoRoot 'EduNation.Infrastructure\EduNation.Infrastructure.csproj'
$apiDll = Join-Path $repoRoot 'EduNation.API\bin\Debug\net10.0\EduNation.API.dll'
$seederProject = Join-Path $repoRoot 'tools\EduNation.TestDataSeeder\EduNation.TestDataSeeder.csproj'
$vaultScript = Join-Path $env:LOCALAPPDATA 'EduNation-MFA\edunation-mfa.ps1'
$userSecretsPath = Join-Path $env:APPDATA 'Microsoft\UserSecrets\64625717-6c05-4845-805d-51f6c27358ba\secrets.json'

$previousEnvironment = $env:ASPNETCORE_ENVIRONMENT
$previousDatabase = $env:EDUNATION_TEST_DATABASE
$previousConnection = $env:ConnectionStrings__DefaultConnection
$previousMigrationConnection = $env:ConnectionStrings__MigrationConnection
$apiProcess = $null
$testExitCode = 1

try {
    if (-not (Test-Path -LiteralPath $vaultScript)) { throw 'The local DPAPI MFA vault is missing.' }
    if (-not (Test-Path -LiteralPath $userSecretsPath)) { throw 'The local API user-secrets file is missing.' }

    $passwordOutput = & powershell.exe -NoProfile -NonInteractive -File $vaultScript -Action GetSecret -Name test-password
    $testPassword = ($passwordOutput -join '').Trim()
    if ([string]::IsNullOrWhiteSpace($testPassword)) { throw 'The encrypted test password could not be read from the local vault.' }

    $secrets = Get-Content -LiteralPath $userSecretsPath -Raw | ConvertFrom-Json
    $defaultConnection = [string]$secrets.'ConnectionStrings:DefaultConnection'
    $expectedServer = [regex]::Escape("$env:COMPUTERNAME\SQLEXPRESS")
    if ($defaultConnection -notmatch "(?i)(Server|Data Source)=$expectedServer(?:;|$)") {
        throw 'Safety stop: the configured SQL Server is not this computer''s local SQLEXPRESS instance.'
    }
    $e2eConnection = [regex]::Replace($defaultConnection, '(?i)(Initial Catalog|Database)=[^;]+', 'Database=EduNationE2E')
    if ($e2eConnection -notmatch '(?i)(Initial Catalog|Database)=EduNationE2E(?:;|$)') {
        throw 'Safety stop: could not force the isolated EduNationE2E database.'
    }
    $serverMatch = [regex]::Match($defaultConnection, '(?i)(?:Server|Data Source)=([^;]+)')
    if (-not $serverMatch.Success) { throw 'Safety stop: the local SQL Server host could not be determined.' }
    $e2eMigrationConnection = "Server=$($serverMatch.Groups[1].Value);Database=EduNationE2E;Integrated Security=True;TrustServerCertificate=True;Pooling=False;Application Name=EduNation E2E Migrations"

    $env:ASPNETCORE_ENVIRONMENT = 'Development'
    $env:EDUNATION_TEST_DATABASE = 'EduNationE2E'
    $env:EDUNATION_TEST_PASSWORD = $testPassword
    $env:E2E_TEST_PASSWORD = $testPassword
    $env:E2E_MFA_VAULT_SCRIPT = $vaultScript
    $env:E2E_TEACHER_EMAIL = 'teacher@edunation.test'
    $env:E2E_TEACHER_PASSWORD = $testPassword
    $env:E2E_STUDENT_EMAIL = 'student@edunation.test'
    $env:E2E_STUDENT_PASSWORD = $testPassword
    $env:E2E_GUARDIAN_EMAIL = 'guardian@edunation.test'
    $env:E2E_GUARDIAN_PASSWORD = $testPassword
    $env:PLAYWRIGHT_HEADLESS = 'true'
    $env:ConnectionStrings__DefaultConnection = $e2eConnection
    $env:ConnectionStrings__MigrationConnection = $e2eMigrationConnection

    Write-Host 'Applying pending migrations only to the isolated local EduNationE2E database...'
    & dotnet ef database update --project $infrastructureProject --startup-project $apiProject
    if ($LASTEXITCODE -ne 0) { throw 'Could not apply the current schema to the isolated EduNationE2E database.' }

    Write-Host 'Preparing only the isolated local EduNationE2E database...'
    & dotnet run --project $seederProject -- --apply
    if ($LASTEXITCODE -ne 0) { throw 'The local test-account seeder failed.' }

    $listener = Get-NetTCPConnection -State Listen -LocalPort 5261 -ErrorAction SilentlyContinue
    if ($listener) {
        throw 'Port 5261 is already in use. Stop the existing API process or verify that it is connected to EduNationE2E before retrying.'
    }

    Write-Host 'Building the API for local E2E execution...'
    & dotnet build $apiProject -m:1 /p:BuildInParallel=false
    if ($LASTEXITCODE -ne 0) { throw 'The API build failed.' }
    if (-not (Test-Path -LiteralPath $apiDll)) { throw 'The API output DLL was not found after build.' }

    Write-Host 'Starting the API against EduNationE2E...'
    $apiProcess = Start-Process -FilePath 'dotnet.exe' -ArgumentList @($apiDll, '--urls', 'http://localhost:5261') -WorkingDirectory $repoRoot -PassThru -WindowStyle Hidden

    $healthy = $false
    for ($attempt = 0; $attempt -lt 45; $attempt++) {
        if ($apiProcess.HasExited) { throw 'The local API process exited before becoming healthy.' }
        try {
            $response = Invoke-WebRequest -UseBasicParsing -Proxy $null -Uri 'http://127.0.0.1:5261/health/live' -TimeoutSec 5
            if ($response.StatusCode -eq 200) { $healthy = $true; break }
        }
        catch { Start-Sleep -Seconds 2 }
    }
    if (-not $healthy) { throw 'The local API did not become healthy within 90 seconds.' }

    Write-Host 'Resetting MFA to a clean state only for the four local .test administrative accounts...'
    & dotnet run --project $seederProject -- --reset-demo-mfa
    if ($LASTEXITCODE -ne 0) { throw 'Could not prepare the local administrative MFA accounts.' }

    Push-Location $webDirectory
    try {
        Write-Host 'Running role, messaging and responsive E2E checks in headless Brave...'
        & npx playwright test --project=brave --reporter=line
        $testExitCode = $LASTEXITCODE
    }
    finally {
        Pop-Location
    }

    if ($testExitCode -ne 0) { throw "Playwright reported exit code $testExitCode." }
    Write-Host 'SUCCESS: role authorization, messaging and responsive E2E checks completed. MFA seeds and the test password remain encrypted with Windows DPAPI.'
}
catch {
    Write-Error $_
    $testExitCode = 1
}
finally {
    if ($apiProcess -and -not $apiProcess.HasExited) {
        Stop-Process -Id $apiProcess.Id -Force -ErrorAction SilentlyContinue
    }
    if ($null -eq $previousEnvironment) { Remove-Item Env:ASPNETCORE_ENVIRONMENT -ErrorAction SilentlyContinue } else { $env:ASPNETCORE_ENVIRONMENT = $previousEnvironment }
    if ($null -eq $previousDatabase) { Remove-Item Env:EDUNATION_TEST_DATABASE -ErrorAction SilentlyContinue } else { $env:EDUNATION_TEST_DATABASE = $previousDatabase }
    if ($null -eq $previousConnection) { Remove-Item Env:ConnectionStrings__DefaultConnection -ErrorAction SilentlyContinue } else { $env:ConnectionStrings__DefaultConnection = $previousConnection }
    if ($null -eq $previousMigrationConnection) { Remove-Item Env:ConnectionStrings__MigrationConnection -ErrorAction SilentlyContinue } else { $env:ConnectionStrings__MigrationConnection = $previousMigrationConnection }
    foreach ($name in @('EDUNATION_TEST_PASSWORD','E2E_TEST_PASSWORD','E2E_MFA_VAULT_SCRIPT','E2E_TEACHER_EMAIL','E2E_TEACHER_PASSWORD','E2E_STUDENT_EMAIL','E2E_STUDENT_PASSWORD','E2E_GUARDIAN_EMAIL','E2E_GUARDIAN_PASSWORD','PLAYWRIGHT_HEADLESS')) {
        Remove-Item "Env:$name" -ErrorAction SilentlyContinue
    }
}

exit $testExitCode
