$ErrorActionPreference = 'Stop'

$previousEnvironment = $env:ASPNETCORE_ENVIRONMENT
$previousAdminExpectation = $env:E2E_EXPECT_ADMIN
$env:ASPNETCORE_ENVIRONMENT = 'Development'

$repositoryRoot = Split-Path -Parent $PSScriptRoot
$seederProject = Join-Path $repositoryRoot 'tools\EduNation.TestDataSeeder\EduNation.TestDataSeeder.csproj'
$webDirectory = Join-Path $repositoryRoot 'EduNation.Web'
$institutionId = 'd1000000-0000-4000-8000-000000000001'
$databaseName = if ([string]::IsNullOrWhiteSpace($env:EDUNATION_TEST_DATABASE)) { 'EduNation' } else { $env:EDUNATION_TEST_DATABASE }
if ($databaseName -notin @('EduNation', 'EduNationE2E')) { throw 'Unsupported local E2E database name.' }
$promoted = $false
$testExitCode = 1
$cleanupExitCode = 0

function Invoke-DemoRoleChange([string]$expectedRole, [string]$targetRole) {
    $sql = @"
SET NOCOUNT ON;
EXEC sys.sp_set_session_context @key=N'InstitutionId', @value='$institutionId';
DECLARE @userId nvarchar(450) =
    (SELECT Id FROM dbo.AspNetUsers WHERE Email = N'coordinator@edunation.test');
DECLARE @expectedRoleId uniqueidentifier =
    (SELECT Id FROM dbo.InstitutionRoles WHERE InstitutionId = '$institutionId' AND Name = N'$expectedRole');
DECLARE @targetRoleId uniqueidentifier =
    (SELECT Id FROM dbo.InstitutionRoles WHERE InstitutionId = '$institutionId' AND Name = N'$targetRole');

IF @userId IS NULL OR @expectedRoleId IS NULL OR @targetRoleId IS NULL
    THROW 51000, 'The expected local demo user or institution role was not found.', 1;

IF (SELECT COUNT(*) FROM dbo.UserInstitutionRoles
    WHERE UserId = @userId AND InstitutionId = '$institutionId') <> 1
    THROW 51001, 'The demo user does not have exactly one assigned institutional role.', 1;

IF NOT EXISTS (SELECT 1 FROM dbo.UserInstitutionRoles
    WHERE UserId = @userId AND InstitutionId = '$institutionId'
      AND InstitutionRoleId = @expectedRoleId)
    THROW 51002, 'The current demo role does not match the expected role. No change was made.', 1;

BEGIN TRANSACTION;
DELETE FROM dbo.UserInstitutionRoles
WHERE UserId = @userId AND InstitutionId = '$institutionId';
INSERT INTO dbo.UserInstitutionRoles (UserId, InstitutionId, InstitutionRoleId)
VALUES (@userId, '$institutionId', @targetRoleId);
UPDATE dbo.UserInstitutions SET Role = N'$targetRole'
WHERE UserId = @userId AND InstitutionId = '$institutionId';
COMMIT TRANSACTION;
"@
    & sqlcmd -S "ALAM-PC\SQLEXPRESS" -d $databaseName -E -b -Q $sql
    if ($LASTEXITCODE -ne 0) {
        throw "Could not temporarily change the demo membership from $expectedRole to $targetRole."
    }
}

Push-Location $webDirectory
try {
    Write-Host 'Temporarily assigning the existing Coordinator demo account the Admin role...'
    Invoke-DemoRoleChange 'Coordinator' 'Admin'
    $promoted = $true

    Write-Host 'Resetting MFA for the local Coordinator demo account...'
    & dotnet run --project $seederProject -- --reset-demo-mfa
    if ($LASTEXITCODE -ne 0) {
        throw 'Could not prepare the local demo account MFA.'
    }

    $env:E2E_EXPECT_ADMIN = 'true'
    Write-Host 'Running the real Brave Admin UI access test...'
    & npx playwright test tests/e2e/administrative-mfa.spec.ts --project=brave --grep 'coordinador'
    $testExitCode = $LASTEXITCODE
}
catch {
    Write-Error $_
    $testExitCode = 1
}
finally {
    if ($promoted) {
        try {
            Write-Host 'Restoring the demo account to its original Coordinator role...'
            Invoke-DemoRoleChange 'Admin' 'Coordinator'
        }
        catch {
            Write-Error "CRITICAL: Could not restore the Coordinator demo membership: $_"
            $cleanupExitCode = 1
        }
    }

    Write-Host 'Restoring the local Coordinator account to its initial MFA setup state...'
    & dotnet run --project $seederProject -- --reset-demo-mfa
    if ($LASTEXITCODE -ne 0) {
        $cleanupExitCode = 1
    }

    Pop-Location
    if ($null -eq $previousEnvironment) {
        Remove-Item Env:ASPNETCORE_ENVIRONMENT -ErrorAction SilentlyContinue
    }
    else {
        $env:ASPNETCORE_ENVIRONMENT = $previousEnvironment
    }

    if ($null -eq $previousAdminExpectation) {
        Remove-Item Env:E2E_EXPECT_ADMIN -ErrorAction SilentlyContinue
    }
    else {
        $env:E2E_EXPECT_ADMIN = $previousAdminExpectation
    }
}

if ($cleanupExitCode -ne 0) { exit $cleanupExitCode }
if ($testExitCode -ne 0) { exit $testExitCode }
exit 0
