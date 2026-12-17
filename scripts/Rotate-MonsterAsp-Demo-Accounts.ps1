$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot
$project = Join-Path $repoRoot 'tools\EduNation.AccountRotation\EduNation.AccountRotation.csproj'
$secretsPath = Join-Path $env:APPDATA 'Microsoft\UserSecrets\64625717-6c05-4845-805d-51f6c27358ba\secrets.json'
$credentialPath = Join-Path ([Environment]::GetFolderPath('MyDocuments')) 'EduNation-Demo-Access-Credentials.txt'
$pendingPath = Join-Path ([Environment]::GetFolderPath('MyDocuments')) ('EduNation-Demo-Credentials-' + [Guid]::NewGuid().ToString('N') + '.pending')
$passwordMap = @{}
$env:ASPNETCORE_ENVIRONMENT = 'DemoSeed'
try {
    if (-not (Test-Path $secretsPath)) { throw 'Local migration credentials were not found.' }
    $secrets = Get-Content -LiteralPath $secretsPath -Raw | ConvertFrom-Json
    $connection = [string]$secrets.'ConnectionStrings:ProductionMigration'
    if ([string]::IsNullOrWhiteSpace($connection)) { throw 'The MonsterASP migration connection is not configured in local user secrets.' }
    $env:EDUNATION_ACCOUNT_ROTATION_CONNECTION = $connection
    Write-Host 'Running read-only preflight against the hosted database...'
    dotnet run --no-build --configuration Release --project $project
    if ($LASTEXITCODE -ne 0) { throw 'Read-only preflight failed. No accounts were changed.' }
    $keys = [ordered]@{
        superadmin = 'superadmin@access.edunation.test'
        owner = 'owner@access.edunation.test'
        admin = 'admin@access.edunation.test'
        coordinator = 'coordinator@access.edunation.test'
        teacher = 'teacher@access.edunation.test'
        student = 'student@access.edunation.test'
        tutor = 'tutor@access.edunation.test'
    }
    foreach ($key in $keys.Keys) {
        do { $bytes = New-Object byte[] 32; $rng = [Security.Cryptography.RandomNumberGenerator]::Create(); try { $rng.GetBytes($bytes) } finally { $rng.Dispose() }; $password = [Convert]::ToBase64String($bytes).TrimEnd('=') + '!Aa1' }
        while ($passwordMap.Values -contains $password)
        $passwordMap[$key] = $password
    }
    $env:EDUNATION_ACCOUNT_ROTATION_PASSWORDS_JSON = $passwordMap | ConvertTo-Json -Compress
    $lines = @(
        'EduNation Demo access credentials'
        "Created: $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss zzz')"
        'Existing institutions retained; all Owner memberships transferred to the replacement Owner.'
        'Guardian account renamed to Tutor. Keep this file private.'
        ''
    )
    foreach ($key in $keys.Keys) { $lines += "$key | $($keys[$key]) | $($passwordMap[$key])" }
    Set-Content -LiteralPath $pendingPath -Value $lines -Encoding UTF8
    $identity = [System.Security.Principal.WindowsIdentity]::GetCurrent().Name
    $acl = [System.Security.AccessControl.FileSecurity]::new()
    $acl.SetAccessRuleProtection($true, $false)
    $rule = [System.Security.AccessControl.FileSystemAccessRule]::new($identity,[System.Security.AccessControl.FileSystemRights]::FullControl,[System.Security.AccessControl.AccessControlType]::Allow)
    $acl.SetAccessRule($rule)
    Set-Acl -LiteralPath $pendingPath -AclObject $acl
    Write-Host 'Applying the seven-account rotation in one SQL transaction...'
    dotnet run --no-build --configuration Release --project $project -- --apply
    if ($LASTEXITCODE -ne 0) { throw 'Account rotation failed and the SQL transaction was rolled back.' }
    if (Test-Path $credentialPath) {
        $retiredPath = Join-Path (Split-Path -Parent $credentialPath) ('EduNation-Demo-Access-Credentials.retired-' + (Get-Date -Format 'yyyyMMdd-HHmmss') + '.txt')
        Move-Item -LiteralPath $credentialPath -Destination $retiredPath
        Set-Acl -LiteralPath $retiredPath -AclObject $acl
    }
    Move-Item -LiteralPath $pendingPath -Destination $credentialPath
    Write-Host 'Replacement credentials saved to the private Documents file. Passwords were not printed.'
}
finally {
    Remove-Item Env:ASPNETCORE_ENVIRONMENT -ErrorAction SilentlyContinue
    Remove-Item Env:EDUNATION_ACCOUNT_ROTATION_CONNECTION -ErrorAction SilentlyContinue
    Remove-Item Env:EDUNATION_ACCOUNT_ROTATION_PASSWORDS_JSON -ErrorAction SilentlyContinue
    if (Test-Path $pendingPath) { Remove-Item -LiteralPath $pendingPath -Force }
    $passwordMap.Clear()
}

