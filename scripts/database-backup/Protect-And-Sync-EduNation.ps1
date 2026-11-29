# Encrypt local SQL backups with AES-256-CBC + HMAC-SHA256, then copy to OneDrive.
[CmdletBinding()]
param(
    [string]$SourceDirectory = 'C:\ProgramData\EduNation\Backups',
    [string]$OneDriveDirectory = (Join-Path $env:OneDrive 'EduNation-Backups'),
    [Parameter(Mandatory=$true)][string]$CertificateThumbprint,
    [int]$RetentionCount = 30
)
$ErrorActionPreference = 'Stop'
$logDir = 'C:\ProgramData\EduNation\Logs'
$logFile = Join-Path $logDir 'offsite-backup.log'
New-Item -ItemType Directory -Path $logDir -Force | Out-Null
New-Item -ItemType Directory -Path $OneDriveDirectory -Force | Out-Null
function Log([string]$Message) {
    $line = '[{0}] {1}' -f (Get-Date -Format 'yyyy-MM-dd HH:mm:ss'), $Message
    Add-Content -LiteralPath $logFile -Value $line
    Write-Output $line
}
$source = @'
using System;
using System.IO;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
public static class EduNationBackupCrypto {
  private static readonly byte[] Magic = Encoding.ASCII.GetBytes("EDUNBK01");
  private sealed class LimitedStream : Stream {
    private readonly Stream s; private long left;
    public LimitedStream(Stream stream, long length) { s=stream; left=length; }
    public override int Read(byte[] b,int o,int c) { if(left<=0)return 0; int n=s.Read(b,o,(int)Math.Min(c,left)); left-=n; return n; }
    public override bool CanRead {get{return true;}} public override bool CanSeek {get{return false;}} public override bool CanWrite {get{return false;}}
    public override long Length {get{throw new NotSupportedException();}} public override long Position {get{throw new NotSupportedException();}set{throw new NotSupportedException();}}
    public override void Flush(){throw new NotSupportedException();} public override long Seek(long o,SeekOrigin so){throw new NotSupportedException();}
    public override void SetLength(long v){throw new NotSupportedException();} public override void Write(byte[] b,int o,int c){throw new NotSupportedException();}
  }
  private static byte[] MacFile(string path,long count,byte[] key) {
    using(var h=new HMACSHA256(key)) using(var f=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read)) {
      byte[] b=new byte[1024*1024]; long left=count;
      while(left>0){int n=f.Read(b,0,(int)Math.Min(b.Length,left)); if(n<=0)throw new EndOfStreamException(); h.TransformBlock(b,0,n,b,0); left-=n;}
      h.TransformFinalBlock(new byte[0],0,0); return h.Hash;
    }
  }
  public static void Encrypt(string input,string output,string keyFile,X509Certificate2 cert) {
    byte[] material=new byte[64], iv=new byte[16]; using(var rng=RandomNumberGenerator.Create()){rng.GetBytes(material);rng.GetBytes(iv);}
    string temp=output+".tmp";
    try {
      using(var aes=Aes.Create()) {
        aes.KeySize=256; aes.Mode=CipherMode.CBC; aes.Padding=PaddingMode.PKCS7; aes.Key=Sub(material,0,32); aes.IV=iv;
        using(var dest=new FileStream(temp,FileMode.Create,FileAccess.Write,FileShare.None)) {
          dest.Write(Magic,0,Magic.Length); dest.Write(iv,0,iv.Length);
          using(var crypto=new CryptoStream(dest,aes.CreateEncryptor(),CryptoStreamMode.Write,true))
          using(var src=new FileStream(input,FileMode.Open,FileAccess.Read,FileShare.Read)) src.CopyTo(crypto);
        }
      }
      long len=new FileInfo(temp).Length; byte[] mac=MacFile(temp,len,Sub(material,32,32));
      using(var dest=new FileStream(temp,FileMode.Append,FileAccess.Write,FileShare.None))dest.Write(mac,0,mac.Length);
      byte[] wrapped=cert.GetRSAPublicKey().Encrypt(material,RSAEncryptionPadding.OaepSHA1);
      File.WriteAllText(keyFile,cert.Thumbprint+Environment.NewLine+Convert.ToBase64String(wrapped),Encoding.ASCII);
      if(File.Exists(output))File.Delete(output); File.Move(temp,output);
    } finally { if(File.Exists(temp))File.Delete(temp); Array.Clear(material,0,material.Length); }
  }
  public static void Decrypt(string input,string keyFile,string output,X509Certificate2 cert) {
    string[] lines=File.ReadAllLines(keyFile); if(lines.Length<2 || !String.Equals(lines[0].Trim(),cert.Thumbprint,StringComparison.OrdinalIgnoreCase))throw new CryptographicException("Key sidecar certificate thumbprint mismatch.");
    byte[] material=cert.GetRSAPrivateKey().Decrypt(Convert.FromBase64String(lines[1].Trim()),RSAEncryptionPadding.OaepSHA1);
    try {
      var fi=new FileInfo(input); if(fi.Length<56)throw new InvalidDataException("Encrypted backup is too short.");
      long signed=fi.Length-32; byte[] expected=new byte[32];
      using(var f=new FileStream(input,FileMode.Open,FileAccess.Read,FileShare.Read)){f.Position=signed; if(f.Read(expected,0,32)!=32)throw new EndOfStreamException();}
      byte[] actual=MacFile(input,signed,Sub(material,32,32)); int diff=0; for(int i=0;i<32;i++)diff|=expected[i]^actual[i]; if(diff!=0)throw new CryptographicException("Encrypted backup HMAC validation failed.");
      using(var f=new FileStream(input,FileMode.Open,FileAccess.Read,FileShare.Read)) {
        byte[] magic=new byte[8],iv=new byte[16]; f.Read(magic,0,8); f.Read(iv,0,16);
        for(int i=0;i<8;i++)if(magic[i]!=Magic[i])throw new InvalidDataException("Unknown EduNation encrypted backup format.");
        f.Position=24;
        using(var aes=Aes.Create()) {
          aes.KeySize=256;aes.Mode=CipherMode.CBC;aes.Padding=PaddingMode.PKCS7;aes.Key=Sub(material,0,32);aes.IV=iv;
          using(var limited=new LimitedStream(f,signed-24))
          using(var crypto=new CryptoStream(limited,aes.CreateDecryptor(),CryptoStreamMode.Read))
          using(var dest=new FileStream(output,FileMode.Create,FileAccess.Write,FileShare.None))crypto.CopyTo(dest);
        }
      }
    } catch { if(File.Exists(output))File.Delete(output); throw; }
    finally { Array.Clear(material,0,material.Length); }
  }
  private static byte[] Sub(byte[] a,int start,int len){byte[] b=new byte[len];Buffer.BlockCopy(a,start,b,0,len);return b;}
}
'@
if (-not ('EduNationBackupCrypto' -as [type])) { Add-Type -TypeDefinition $source -Language CSharp }
$cert = Get-ChildItem Cert:\CurrentUser\My | Where-Object { $_.Thumbprint -eq ($CertificateThumbprint -replace '\s','') -and $_.HasPrivateKey } | Select-Object -First 1
if (-not $cert) { throw "Encryption certificate with private key not found: $CertificateThumbprint" }
if (-not $env:OneDrive -or -not (Test-Path -LiteralPath $env:OneDrive)) { throw 'OneDrive Personal root is unavailable.' }
if (-not (Get-Process OneDrive -ErrorAction SilentlyContinue)) { throw 'OneDrive sync client is not running; refusing to claim an offsite copy.' }
try {
    $bakFiles = Get-ChildItem -LiteralPath $SourceDirectory -Filter 'EduNation_FULL_*.bak' -File | Sort-Object LastWriteTime
    if (-not $bakFiles) { throw 'No local EduNation full backups found.' }
    foreach ($bak in $bakFiles) {
        $encName = $bak.Name + '.enc'
        $keyName = $encName + '.key'
        $encLocal = Join-Path $SourceDirectory $encName
        $keyLocal = Join-Path $SourceDirectory $keyName
        $encRemote = Join-Path $OneDriveDirectory $encName
        $keyRemote = Join-Path $OneDriveDirectory $keyName
        $manifestRemote = Join-Path $OneDriveDirectory ($encName + '.json')
        if (-not (Test-Path -LiteralPath $encLocal) -or -not (Test-Path -LiteralPath $keyLocal)) {
            Log "Encrypting $($bak.Name)"
            [EduNationBackupCrypto]::Encrypt($bak.FullName,$encLocal,$keyLocal,$cert)
            # Verify cryptographic integrity and decryptability before any cloud copy.
            $verify = Join-Path $env:TEMP ([guid]::NewGuid().ToString() + '.bak')
            try {
                [EduNationBackupCrypto]::Decrypt($encLocal,$keyLocal,$verify,$cert)
                $sourceHash=(Get-FileHash -LiteralPath $bak.FullName -Algorithm SHA256).Hash
                $verifyHash=(Get-FileHash -LiteralPath $verify -Algorithm SHA256).Hash
                if($sourceHash -ne $verifyHash){throw "Decryption verification hash mismatch for $($bak.Name)"}
            } finally { Remove-Item -LiteralPath $verify -Force -ErrorAction SilentlyContinue }
        }
        $encHash=(Get-FileHash -LiteralPath $encLocal -Algorithm SHA256).Hash
        $keyHash=(Get-FileHash -LiteralPath $keyLocal -Algorithm SHA256).Hash
        $manifest=[ordered]@{format='EduNationBackupCrypto/1';sourceFile=$bak.Name;encryptedFile=$encName;encryptedSha256=$encHash;keyFile=$keyName;keySha256=$keyHash;certificateThumbprint=$cert.Thumbprint;createdUtc=(Get-Date $bak.LastWriteTimeUtc -Format 'o')}
        $alreadyStaged=$false
        if((Test-Path -LiteralPath $encRemote) -and (Test-Path -LiteralPath $keyRemote) -and (Test-Path -LiteralPath $manifestRemote)){
            try {
                $remoteManifest=Get-Content -LiteralPath $manifestRemote -Raw | ConvertFrom-Json
                $alreadyStaged=($remoteManifest.encryptedSha256 -eq $encHash -and $remoteManifest.keySha256 -eq $keyHash)
            } catch { $alreadyStaged=$false }
        }
        if($alreadyStaged){
            Log "Encrypted backup already staged; hashes unchanged: $encName"
        } else {
            $manifestLocal=Join-Path $env:TEMP ($encName+'.json')
            $manifest | ConvertTo-Json | Set-Content -LiteralPath $manifestLocal -Encoding UTF8
            foreach($pair in @(@($encLocal,$encRemote),@($keyLocal,$keyRemote),@($manifestLocal,$manifestRemote))){
                $tmp=$pair[1]+'.uploading'
                Copy-Item -LiteralPath $pair[0] -Destination $tmp -Force
                $h1=(Get-FileHash -LiteralPath $pair[0] -Algorithm SHA256).Hash
                $h2=(Get-FileHash -LiteralPath $tmp -Algorithm SHA256).Hash
                if($h1 -ne $h2){Remove-Item $tmp -Force -ErrorAction SilentlyContinue; throw "Copy hash mismatch: $($pair[1])"}
                Move-Item -LiteralPath $tmp -Destination $pair[1] -Force
            }
            Remove-Item -LiteralPath $manifestLocal -Force -ErrorAction SilentlyContinue
            Log "Encrypted copy staged and hash-verified in OneDrive sync folder: $encName; SHA256=$encHash"
        }
    }
    # Retain the newest N encrypted backup sets in the OneDrive sync folder.
    $remoteSets=Get-ChildItem -LiteralPath $OneDriveDirectory -Filter 'EduNation_FULL_*.bak.enc' -File | Sort-Object LastWriteTime -Descending
    foreach($old in ($remoteSets | Select-Object -Skip $RetentionCount)){
        foreach($suffix in @('','.key','.json')){ $p=$old.FullName+$suffix; if(Test-Path -LiteralPath $p){Remove-Item -LiteralPath $p -Force} }
    }
    # Keep a bounded local cache of encrypted copies as well.
    $localSets=Get-ChildItem -LiteralPath $SourceDirectory -Filter 'EduNation_FULL_*.bak.enc' -File | Sort-Object LastWriteTime -Descending
    foreach($old in ($localSets | Select-Object -Skip $RetentionCount)){
        foreach($suffix in @('','.key')){ $p=$old.FullName+$suffix; if(Test-Path -LiteralPath $p){Remove-Item -LiteralPath $p -Force} }
    }
    Log "Offsite staging completed. Retention keeps the newest $RetentionCount encrypted sets in both local cache and OneDrive sync folder. OneDrive cloud upload completion is tracked by the OneDrive client, not inferred from local copy."
    exit 0
} catch {
    Log ("OFFSITE BACKUP FAILED: " + $_.Exception.Message)
    try { & "$env:WINDIR\System32\msg.exe" * "EduNation backup warning: offsite encrypted copy failed. Check C:\ProgramData\EduNation\Logs\offsite-backup.log" | Out-Null } catch {}
    exit 1
}
