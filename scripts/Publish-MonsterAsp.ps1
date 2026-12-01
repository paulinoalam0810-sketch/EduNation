$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot
$webProject = Join-Path $repoRoot 'EduNation.Web'
$apiProject = Join-Path $repoRoot 'EduNation.API\EduNation.API.csproj'
$publishDir = Join-Path $repoRoot 'artifacts\monsterasp-publish'

Push-Location $webProject
try {
    if (-not (Test-Path (Join-Path $webProject 'node_modules'))) {
        npm ci --no-audit --no-fund
        if ($LASTEXITCODE -ne 0) { throw 'npm ci failed.' }
    }

    npm run build
    if ($LASTEXITCODE -ne 0) { throw 'Frontend production build failed.' }
}
finally {
    Pop-Location
}

if (-not (Test-Path (Join-Path $repoRoot 'EduNation.API\wwwroot\index.html'))) {
    throw 'Frontend output was not generated in EduNation.API\wwwroot.'
}

if (Test-Path $publishDir) {
    Remove-Item $publishDir -Recurse -Force
}

dotnet publish $apiProject --configuration Release --output $publishDir
if ($LASTEXITCODE -ne 0) { throw 'API publish failed.' }

$zipPath = Join-Path $repoRoot 'artifacts\EduNation-MonsterAsp.zip'
if (Test-Path $zipPath) { Remove-Item $zipPath -Force }
Compress-Archive -Path (Join-Path $publishDir '*') -DestinationPath $zipPath -CompressionLevel Optimal

$migrationScript = Join-Path $repoRoot 'artifacts\monsterasp-database.sql'
$env:ConnectionStrings__MigrationConnection = 'Server=127.0.0.1;Database=EduNationMigrationScriptOnly;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;'
try {
    dotnet ef migrations script --idempotent --no-build --configuration Release --project (Join-Path $repoRoot 'EduNation.Infrastructure') --startup-project $apiProject --output $migrationScript
    if ($LASTEXITCODE -ne 0) { throw 'Idempotent database migration script generation failed.' }
}
finally {
    Remove-Item Env:ConnectionStrings__MigrationConnection -ErrorAction SilentlyContinue
}

Write-Host ''
Write-Host 'EduNation publish package created:' -ForegroundColor Green
Write-Host $publishDir
Write-Host 'ZIP ready to upload to MonsterASP.NET:' -ForegroundColor Green
Write-Host $zipPath
Write-Host 'Idempotent SQL migration script:' -ForegroundColor Green
Write-Host $migrationScript
Write-Host 'This package contains the React frontend and ASP.NET Core API in one website.'
Write-Host 'Configure ASPNETCORE_ENVIRONMENT=Demo and the required environment variables in the hosting control panel.'
