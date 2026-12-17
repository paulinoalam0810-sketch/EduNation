[CmdletBinding()]
param([string]$BaseUrl='https://edunation.runasp.net',[string]$CredentialsPath=(Join-Path ([Environment]::GetFolderPath('MyDocuments')) 'EduNation-Demo-Access-Credentials.txt'))
$ErrorActionPreference='Stop'
$base=$BaseUrl.TrimEnd('/')
$institutionId='d1000000-0000-4000-8000-000000000101'
$roles=@('superadmin','owner','admin','coordinator')
$vault=Join-Path $env:LOCALAPPDATA 'EduNation-MFA\edunation-mfa.ps1'
$secretPath=Join-Path $env:APPDATA 'Microsoft\UserSecrets\64625717-6c05-4845-805d-51f6c27358ba\secrets.json'
$accounts=@{}
foreach($line in Get-Content -LiteralPath $CredentialsPath){if($line -match '^\s*(superadmin|owner|admin|coordinator|teacher)\s*\|\s*([^|]+)\s*\|\s*(.+?)\s*$'){$accounts[$Matches[1].ToLowerInvariant()]=@{Email=$Matches[2].Trim();Password=$Matches[3].Trim()}}}
if(@($roles|Where-Object{-not $accounts.ContainsKey($_)}).Count){throw 'Official credentials file is missing one or more privileged roles.'}
if(!(Test-Path $vault)){throw 'Encrypted MFA vault helper is missing.'}
$config=Get-Content -LiteralPath $secretPath -Raw|ConvertFrom-Json
$connText=[string]$config.'ConnectionStrings:ProductionMigration'
if(!$connText){throw 'Production migration connection is unavailable.'}
function Save-Encrypted([string]$alias,[string]$value){
 $env:EDUNATION_SECRET_INPUT=$value
 try{$null=& powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -File $vault -Action SetSecret -Name $alias 2>$null;if($LASTEXITCODE -ne 0){throw "Encrypted vault save failed for $alias."}}
 finally{Remove-Item Env:EDUNATION_SECRET_INPUT -ErrorAction SilentlyContinue}
}
function Get-Code([string]$alias){
 $v=(& powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -File $vault -Action Code -Name $alias 2>$null|Out-String).Trim()
 if($v -notmatch '^\d{6}$'){throw "Could not generate current TOTP for $alias."};return $v
}
function Post-Json([string]$path,[hashtable]$body,[hashtable]$headers){
 return Invoke-RestMethod -UseBasicParsing -Proxy $null -Uri "$base$path" -Method Post -Headers $headers -ContentType 'application/json' -Body ($body|ConvertTo-Json -Compress) -TimeoutSec 30
}
$db=[System.Data.SqlClient.SqlConnection]::new($connText)
$done=[System.Collections.Generic.List[string]]::new()
try{
 $db.Open()
 foreach($role in $roles){
  $a=$accounts[$role];$headers=@{Accept='application/json'}
  if($role -ne 'superadmin'){$headers['X-Institution-Id']=$institutionId}
  $tx=$db.BeginTransaction()
  try{
   $cmd=$db.CreateCommand();$cmd.Transaction=$tx
   $cmd.CommandText='UPDATE dbo.AspNetUsers SET TwoFactorEnabled=0, AccessFailedCount=0, LockoutEnd=NULL WHERE Email=@email AND TwoFactorEnabled=1'
   $p=$cmd.Parameters.Add('@email',[System.Data.SqlDbType]::NVarChar,256);$p.Value=$a.Email
   $n=$cmd.ExecuteNonQuery();$tx.Commit()
   if($n -ne 1){throw "Expected one enabled MFA record for $role; matched $n."}
  }catch{try{$tx.Rollback()}catch{};throw}
  Start-Sleep -Seconds 5
  $setup=Post-Json '/api/auth/mfa/setup' @{email=$a.Email;password=$a.Password} $headers
  $shared=[string]$setup.sharedKey
  if(!$shared){throw "MFA setup returned no key for $role."}
  Save-Encrypted $role $shared;$shared=$null
  $code=Get-Code $role
  Start-Sleep -Seconds 2
  $enabled=Post-Json '/api/auth/mfa/enable' @{email=$a.Email;password=$a.Password;code=$code} $headers
  $code=$null
  $recovery=ConvertTo-Json -InputObject @($enabled.recoveryCodes) -Compress
  if(!$recovery -or $recovery -eq '[]'){throw "Recovery codes missing for $role."}
  Save-Encrypted "recovery-$role" $recovery;$recovery=$null
  Start-Sleep -Seconds 5
  $loginBody=@{email=$a.Email;password=$a.Password;twoFactorCode=(Get-Code $role)}
  if($role -ne 'superadmin'){$loginBody.institutionId=$institutionId}
  $session=Post-Json '/api/auth/login' $loginBody $headers
  if(!$session.token){throw "MFA login did not issue a session for $role."}
  $meHeaders=@{Accept='application/json';Authorization="Bearer $($session.token)"}
  if($role -ne 'superadmin'){$meHeaders['X-Institution-Id']=$institutionId}
  $me=Invoke-WebRequest -UseBasicParsing -Proxy $null -Uri "$base/api/auth/me" -Headers $meHeaders -TimeoutSec 20
  if([int]$me.StatusCode -ne 200){throw "/me validation failed for $role."}
  $profile=$me.Content|ConvertFrom-Json
  if(@($profile.roles|Where-Object{$_ -ieq $(if($role -eq 'superadmin'){'SuperAdmin'}else{$role})}).Count -lt 1){throw "/me returned an unexpected role for $role."}
  if($role -eq 'superadmin'){
   if($profile.institutionId){throw 'SuperAdmin session unexpectedly contains an institution scope.'}
  }elseif($profile.institutionId -ne $institutionId){throw "/me returned an unexpected institution for $role."}
  $done.Add($role)
  Write-Host "$role : MFA reset, re-enrolled, recovery stored encrypted, login and /me verified."
  Start-Sleep -Seconds 6
 }
}finally{
 if($db.State -ne 'Closed'){$db.Close()};$db.Dispose()
 foreach($a in $accounts.Values){$a.Password=$null}
}
if($done.Count -ne 4){throw "Only $($done.Count) of four eligible privileged accounts were completed."}
Write-Host 'All four eligible privileged accounts completed MFA re-enrollment and session verification.'
