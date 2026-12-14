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

function Get-CryptoRandomIndex([int]$Max, [Security.Cryptography.RandomNumberGenerator]$Generator) {
    $bytes = New-Object byte[] 1
    $limit = 256 - (256 % $Max)
    do { $Generator.GetBytes($bytes) } while ([int]$bytes[0] -ge $limit)
    return [int]($bytes[0] % $Max)
}

function New-StrongPassword {
    $upper = 'ABCDEFGHJKLMNPQRSTUVWXYZ'
    $lower = 'abcdefghijkmnopqrstuvwxyz'
    $digits = '23456789'
    $symbols = '!#$%*-_+='
    $all = $upper + $lower + $digits + $symbols
    $chars = [System.Collections.Generic.List[char]]::new()
    $rng = [Security.Cryptography.RandomNumberGenerator]::Create()
    try {
        $chars.Add($upper[(Get-CryptoRandomIndex $upper.Length $rng)])
        $chars.Add($lower[(Get-CryptoRandomIndex $lower.Length $rng)])
        $chars.Add($digits[(Get-CryptoRandomIndex $digits.Length $rng)])
        $chars.Add($symbols[(Get-CryptoRandomIndex $symbols.Length $rng)])
        for ($i = 0; $i -lt 20; $i++) {
            $chars.Add($all[(Get-CryptoRandomIndex $all.Length $rng)])
        }
        for ($i = $chars.Count - 1; $i -gt 0; $i--) {
            $j = Get-CryptoRandomIndex ($i + 1) $rng
            $temp = $chars[$i]
            $chars[$i] = $chars[$j]
            $chars[$j] = $temp
        }
        return -join $chars
    }
    finally {
        $rng.Dispose()
    }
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
$passwordMap = @{}
$credentialTempPath = $null
$credentialPath = Join-Path ([Environment]::GetFolderPath('MyDocuments')) 'EduNation-Demo-Access-Credentials.txt'

try {
    $env:ASPNETCORE_ENVIRONMENT = 'DemoSeed'
    $env:EDUNATION_DEMO_SEED_CONNECTION = (Convert-SecureStringToPlainText $connectionSecure).Trim()

    if ($Apply) {
        if (Test-Path $credentialPath) {
            throw "Credential file already exists; move or securely archive it first: $credentialPath"
        }

        foreach ($key in $accountEmails.Keys) {
            $passwordMap[$key] = New-StrongPassword
        }
        $env:EDUNATION_DEMO_ACCOUNT_PASSWORDS_JSON = $passwordMap | ConvertTo-Json -Compress

        $credentialLines = @(
            'EduNation Demo access credentials'
            "Created: $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss zzz')"
            'Institution: EduNation Demo Academy'
            'Keep this file private. These are initial account passwords.'
            ''
        )
        foreach ($key in $accountEmails.Keys) {
            $credentialLines += "$key | $($accountEmails[$key]) | $($passwordMap[$key])"
        }

        $documents = Split-Path -Parent $credentialPath
        if (-not (Test-Path $documents)) {
            New-Item -ItemType Directory -Path $documents -Force | Out-Null
        }
        $credentialTempPath = Join-Path $documents ("EduNation-Demo-Credentials-" + [Guid]::NewGuid().ToString('N') + ".pending")
        Set-Content -LiteralPath $credentialTempPath -Value $credentialLines -Encoding UTF8

        $identity = [System.Security.Principal.WindowsIdentity]::GetCurrent().Name
        $acl = [System.Security.AccessControl.FileSecurity]::new()
        $acl.SetAccessRuleProtection($true, $false)
        $rule = [System.Security.AccessControl.FileSystemAccessRule]::new(
            $identity,
            [System.Security.AccessControl.FileSystemRights]::FullControl,
            [System.Security.AccessControl.AccessControlType]::Allow
        )
        $acl.SetAccessRule($rule)
        Set-Acl -LiteralPath $credentialTempPath -AclObject $acl
    }

    $arguments = @()
    if ($Apply) { $arguments += '--apply' }

    Push-Location $repoRoot
    try {
        dotnet run --configuration Release --project $project -- @arguments
        if ($LASTEXITCODE -ne 0) { throw 'Official account provisioning failed.' }
    }
    finally { Pop-Location }

    if ($Apply) {
        Move-Item -LiteralPath $credentialTempPath -Destination $credentialPath
        $credentialTempPath = $null
        Write-Host ''
        Write-Host 'Provisioning completed. The seven unique passwords were saved in a private file:'
        Write-Host $credentialPath
        Write-Host 'Open that file and keep it somewhere secure. Do not share it publicly.'
    }
}
finally {
    Remove-Item Env:ASPNETCORE_ENVIRONMENT -ErrorAction SilentlyContinue
    Remove-Item Env:EDUNATION_DEMO_SEED_CONNECTION -ErrorAction SilentlyContinue
    Remove-Item Env:EDUNATION_DEMO_ACCOUNT_PASSWORDS_JSON -ErrorAction SilentlyContinue
    if ($credentialTempPath -and (Test-Path $credentialTempPath)) {
        Remove-Item -LiteralPath $credentialTempPath -Force
    }
    $connectionSecure.Dispose()
    $passwordMap.Clear()
}
