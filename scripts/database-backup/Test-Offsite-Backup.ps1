[CmdletBinding()]
param(
 [Parameter(Mandatory=$true)][string]$CertificateThumbprint,
 [string]$BackupDirectory='C:\ProgramData\EduNation\Backups',
 [string]$OneDriveDirectory=(Join-Path $env:OneDrive 'EduNation-Backups'),
 [switch]$RestoreToTemporarySqlDatabase
)
$ErrorActionPreference='Stop'
$source=@'
using System;
using System.IO;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
public static class EduNationBackupCryptoTest {
 private static readonly byte[] Magic=Encoding.ASCII.GetBytes("EDUNBK01");
 private sealed class LimitedStream:Stream {
  private readonly Stream s; private long left; public LimitedStream(Stream x,long n){s=x;left=n;}
  public override int Read(byte[] b,int o,int c){if(left<=0)return 0;int n=s.Read(b,o,(int)Math.Min(c,left));left-=n;return n;}
  public override bool CanRead{get{return true;}} public override bool CanSeek{get{return false;}} public override bool CanWrite{get{return false;}}
  public override long Length{get{throw new NotSupportedException();}} public override long Position{get{throw new NotSupportedException();}set{throw new NotSupportedException();}}
  public override void Flush(){throw new NotSupportedException();} public override long Seek(long o,SeekOrigin so){throw new NotSupportedException();} public override void SetLength(long v){throw new NotSupportedException();} public override void Write(byte[] b,int o,int c){throw new NotSupportedException();}
 }
 private static byte[] Part(byte[] a,int o,int n){byte[] b=new byte[n];Buffer.BlockCopy(a,o,b,0,n);return b;}
 public static void Decrypt(string input,string keyFile,string output,X509Certificate2 cert){
  string[] lines=File.ReadAllLines(keyFile);if(lines.Length<2||!String.Equals(lines[0].Trim(),cert.Thumbprint,StringComparison.OrdinalIgnoreCase))throw new CryptographicException("Certificate thumbprint mismatch.");
  byte[] material=cert.GetRSAPrivateKey().Decrypt(Convert.FromBase64String(lines[1].Trim()),RSAEncryptionPadding.OaepSHA1);
  try{
   var fi=new FileInfo(input);if(fi.Length<56)throw new InvalidDataException("Encrypted file too short.");long signed=fi.Length-32;byte[] expected=new byte[32];
   using(var f=new FileStream(input,FileMode.Open,FileAccess.Read,FileShare.Read)){f.Position=signed;if(f.Read(expected,0,32)!=32)throw new EndOfStreamException();}
   byte[] actual;using(var h=new HMACSHA256(Part(material,32,32)))using(var f=new FileStream(input,FileMode.Open,FileAccess.Read,FileShare.Read)){byte[] b=new byte[1024*1024];long left=signed;while(left>0){int n=f.Read(b,0,(int)Math.Min(b.Length,left));if(n<=0)throw new EndOfStreamException();h.TransformBlock(b,0,n,b,0);left-=n;}h.TransformFinalBlock(new byte[0],0,0);actual=h.Hash;}
   int diff=0;for(int i=0;i<32;i++)diff|=expected[i]^actual[i];if(diff!=0)throw new CryptographicException("HMAC check failed.");
   using(var f=new FileStream(input,FileMode.Open,FileAccess.Read,FileShare.Read)){byte[] magic=new byte[8],iv=new byte[16];f.Read(magic,0,8);f.Read(iv,0,16);for(int i=0;i<8;i++)if(magic[i]!=Magic[i])throw new InvalidDataException("Unknown format.");f.Position=24;
    using(var aes=Aes.Create()){aes.KeySize=256;aes.Mode=CipherMode.CBC;aes.Padding=PaddingMode.PKCS7;aes.Key=Part(material,0,32);aes.IV=iv;
     using(var limited=new LimitedStream(f,signed-24))using(var crypto=new CryptoStream(limited,aes.CreateDecryptor(),CryptoStreamMode.Read))using(var dest=new FileStream(output,FileMode.Create,FileAccess.Write,FileShare.None))crypto.CopyTo(dest);
    }
   }
  }catch{if(File.Exists(output))File.Delete(output);throw;}finally{Array.Clear(material,0,material.Length);}
 }
}
'@
if(-not('EduNationBackupCryptoTest' -as [type])){Add-Type -TypeDefinition $source -Language CSharp}
$cert=Get-ChildItem Cert:\CurrentUser\My | Where-Object {$_.Thumbprint -eq ($CertificateThumbprint -replace '\s','') -and $_.HasPrivateKey} | Select-Object -First 1
if(-not $cert){throw 'Decryption certificate with private key not found.'}
$encrypted=Get-ChildItem -LiteralPath $OneDriveDirectory -Filter 'EduNation_FULL_*.bak.enc' -File | Sort-Object LastWriteTime -Descending | Select-Object -First 1
if(-not $encrypted){throw 'No encrypted backup found in the OneDrive sync folder.'}
$keyFile=$encrypted.FullName+'.key'
$manifestFile=$encrypted.FullName+'.json'
if(-not(Test-Path $keyFile) -or -not(Test-Path $manifestFile)){throw 'Encrypted backup key or manifest is missing.'}
$manifest=Get-Content $manifestFile -Raw | ConvertFrom-Json
if((Get-FileHash $encrypted.FullName -Algorithm SHA256).Hash -ne $manifest.encryptedSha256){throw 'Encrypted file SHA256 does not match manifest.'}
if((Get-FileHash $keyFile -Algorithm SHA256).Hash -ne $manifest.keySha256){throw 'Wrapped key SHA256 does not match manifest.'}
$temp=Join-Path $BackupDirectory ('EduNation_OffsiteRestore_'+[guid]::NewGuid().ToString()+'.bak')
try{
 [EduNationBackupCryptoTest]::Decrypt($encrypted.FullName,$keyFile,$temp,$cert)
 $sourceFile=Join-Path $BackupDirectory $manifest.sourceFile
 if(Test-Path $sourceFile){
  $sourceHash=(Get-FileHash $sourceFile -Algorithm SHA256).Hash
  $restoredHash=(Get-FileHash $temp -Algorithm SHA256).Hash
  if($sourceHash -ne $restoredHash){throw 'Decrypted backup does not match original local backup.'}
 }
 Write-Output 'OFFSITE DECRYPTION VALIDATION SUCCEEDED.'
 Write-Output "Encrypted file: $($encrypted.Name)"
 Write-Output "Decrypted bytes: $((Get-Item $temp).Length)"
 if($RestoreToTemporarySqlDatabase){
  $restoreScript=Join-Path $PSScriptRoot 'Test-Restore-EduNation.ps1'
  & $restoreScript -BackupFile $temp
  if($LASTEXITCODE -ne 0){throw 'Temporary SQL restore validation failed.'}
 }
} finally {Remove-Item -LiteralPath $temp -Force -ErrorAction SilentlyContinue}
