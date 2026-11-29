# Run interactively once. The PFX password is entered locally and is never written to a script or log.
[CmdletBinding()]
param([Parameter(Mandatory=$true)][string]$CertificateThumbprint)
$ErrorActionPreference='Stop'
$cert=Get-ChildItem Cert:\CurrentUser\My | Where-Object {$_.Thumbprint -eq ($CertificateThumbprint -replace '\s','') -and $_.HasPrivateKey} | Select-Object -First 1
if(-not $cert){throw 'Certificate with private key not found.'}
$directory='C:\ProgramData\EduNation\Recovery'
New-Item -ItemType Directory -Path $directory -Force | Out-Null
$pfx=Join-Path $directory 'EduNation-Recovery-Key.pfx'
Write-Host 'Create a strong unique password. Store it in your password manager, separately from the PFX file.' -ForegroundColor Yellow
$password=Read-Host 'PFX recovery password' -AsSecureString
if($password.Length -lt 14){throw 'Password must contain at least 14 characters.'}
Export-PfxCertificate -Cert $cert -FilePath $pfx -Password $password -CryptoAlgorithmOption AES256_SHA256 | Out-Null
& icacls.exe $directory /inheritance:r /grant:r (([Security.Principal.WindowsIdentity]::GetCurrent().Name)+':(OI)(CI)F') 'NT AUTHORITY\SYSTEM:(OI)(CI)F' 'BUILTIN\Administrators:(OI)(CI)F' | Out-Null
if($LASTEXITCODE -ne 0){throw 'Could not restrict recovery directory permissions.'}
Write-Host "Recovery certificate exported to $pfx" -ForegroundColor Green
Write-Host 'Copy this PFX to an encrypted USB/removable drive or other offline location. Do not place it in OneDrive or beside the encrypted backups.' -ForegroundColor Yellow
