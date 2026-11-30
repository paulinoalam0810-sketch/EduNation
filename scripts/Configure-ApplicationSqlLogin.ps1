param(
    [ValidatePattern("^[A-Za-z0-9_]+$")]
    [string]$DatabaseName = "EduNation"
)

$ErrorActionPreference = "Stop"

$secretsPath = Join-Path $env:APPDATA "Microsoft\UserSecrets\64625717-6c05-4845-805d-51f6c27358ba\secrets.json"
if (-not (Test-Path $secretsPath)) {
    throw "EduNation SQL application credentials were not found in the local User Secrets store."
}

$secrets = Get-Content $secretsPath -Raw | ConvertFrom-Json
$appConnectionString = $secrets.'ConnectionStrings:DefaultConnection'
if ([string]::IsNullOrWhiteSpace($appConnectionString)) {
    throw "The application connection string is missing from User Secrets."
}

$appBuilder = New-Object System.Data.SqlClient.SqlConnectionStringBuilder($appConnectionString)
$appBuilder["Initial Catalog"] = $DatabaseName
$escapedDatabaseName = $DatabaseName.Replace("]", "]]")
$setDefaultDatabase = if ($DatabaseName -eq "EduNation") { "1" } else { "0" }
if ($appBuilder.IntegratedSecurity -or $appBuilder.UserID -ne "edunation_app" -or [string]::IsNullOrWhiteSpace($appBuilder.Password)) {
    throw "The configured application connection string does not use the dedicated SQL login."
}

$adminBuilder = New-Object System.Data.SqlClient.SqlConnectionStringBuilder
$adminBuilder["Data Source"] = "ALAM-PC\SQLEXPRESS"
$adminBuilder["Initial Catalog"] = "master"
$adminBuilder["Integrated Security"] = $true
$adminBuilder["Encrypt"] = $true
$adminBuilder["TrustServerCertificate"] = $true

$escapedPassword = $appBuilder.Password.Replace("'", "''")
$setupSqlTemplate = Get-Content (Join-Path $PSScriptRoot "Configure-ApplicationSqlLogin.sql") -Raw
$setupSql = $setupSqlTemplate.Replace('$(DatabaseName)', $escapedDatabaseName).Replace('$(ApplicationPassword)', $escapedPassword).Replace('$(SetDefaultDatabase)', $setDefaultDatabase)

$adminConnection = New-Object System.Data.SqlClient.SqlConnection($adminBuilder.ConnectionString)
try {
    $adminConnection.Open()
    $command = $adminConnection.CreateCommand()
    $command.CommandText = $setupSql
    [void]$command.ExecuteNonQuery()
}
finally {
    $adminConnection.Dispose()
}

$appConnection = New-Object System.Data.SqlClient.SqlConnection($appBuilder.ConnectionString)
try {
    $appConnection.Open()
    $command = $appConnection.CreateCommand()
    $command.CommandText = @"
SELECT
    ORIGINAL_LOGIN() AS LoginName,
    USER_NAME() AS DatabaseUser,
    IS_SRVROLEMEMBER('sysadmin') AS IsSysadmin,
    IS_ROLEMEMBER('db_owner') AS IsDbOwner,
    HAS_PERMS_BY_NAME('dbo.Students', 'OBJECT', 'SELECT') AS CanReadStudents,
    HAS_PERMS_BY_NAME('dbo.Students', 'OBJECT', 'ALTER') AS CanAlterStudents,
    HAS_PERMS_BY_NAME('dbo.__EFMigrationsHistory', 'OBJECT', 'INSERT') AS CanModifyMigrationHistory,
    HAS_PERMS_BY_NAME('dbo.AspNetRoles', 'OBJECT', 'INSERT') AS CanInsertGlobalRoles,
    HAS_PERMS_BY_NAME('dbo.AspNetRoles', 'OBJECT', 'UPDATE') AS CanUpdateGlobalRoles,
    HAS_PERMS_BY_NAME('dbo.AspNetUserRoles', 'OBJECT', 'INSERT') AS CanAssignGlobalRoles,
    HAS_PERMS_BY_NAME('dbo.AspNetUserRoles', 'OBJECT', 'DELETE') AS CanDeleteGlobalRoleAssignments,
    HAS_PERMS_BY_NAME('Security.AssignSuperAdminRole', 'OBJECT', 'EXECUTE') AS CanUseSuperAdminBootstrap,
    HAS_PERMS_BY_NAME('dbo.AuditLogs', 'OBJECT', 'UPDATE') AS CanUpdateAuditLogs,
    HAS_PERMS_BY_NAME('dbo.AuditLogs', 'OBJECT', 'DELETE') AS CanDeleteAuditLogs,
    HAS_PERMS_BY_NAME('dbo.Students', 'OBJECT', 'DELETE') AS CanHardDeleteStudents,
    HAS_PERMS_BY_NAME('dbo.Institutions', 'OBJECT', 'DELETE') AS CanDeleteInstitutions,
    HAS_PERMS_BY_NAME('dbo.UserInstitutions', 'OBJECT', 'DELETE') AS CanDeleteMemberships,
    HAS_PERMS_BY_NAME('dbo.SubjectCatalogItems', 'OBJECT', 'INSERT') AS CanModifyGlobalSubjectCatalog,
    HAS_PERMS_BY_NAME('dbo.SubjectCatalogItems', 'OBJECT', 'UPDATE') AS CanUpdateGlobalSubjectCatalog;
"@
    $reader = $command.ExecuteReader()
    [void]$reader.Read()
    $result = [pscustomobject]@{
        LoginName = $reader.GetString(0)
        DatabaseUser = $reader.GetString(1)
        IsSysadmin = $reader.GetInt32(2)
        IsDbOwner = $reader.GetInt32(3)
        CanReadStudents = $reader.GetInt32(4)
        CanAlterStudents = $reader.GetInt32(5)
        CanModifyMigrationHistory = if ($reader.IsDBNull(6)) { 0 } else { $reader.GetInt32(6) }
        CanInsertGlobalRoles = if ($reader.IsDBNull(7)) { 0 } else { $reader.GetInt32(7) }
        CanUpdateGlobalRoles = if ($reader.IsDBNull(8)) { 0 } else { $reader.GetInt32(8) }
        CanAssignGlobalRoles = if ($reader.IsDBNull(9)) { 0 } else { $reader.GetInt32(9) }
        CanDeleteGlobalRoleAssignments = if ($reader.IsDBNull(10)) { 0 } else { $reader.GetInt32(10) }
        CanUseSuperAdminBootstrap = if ($reader.IsDBNull(11)) { 0 } else { $reader.GetInt32(11) }
        CanUpdateAuditLogs = if ($reader.IsDBNull(12)) { 0 } else { $reader.GetInt32(12) }
        CanDeleteAuditLogs = if ($reader.IsDBNull(13)) { 0 } else { $reader.GetInt32(13) }
        CanHardDeleteStudents = if ($reader.IsDBNull(14)) { 0 } else { $reader.GetInt32(14) }
        CanDeleteInstitutions = if ($reader.IsDBNull(15)) { 0 } else { $reader.GetInt32(15) }
        CanDeleteMemberships = if ($reader.IsDBNull(16)) { 0 } else { $reader.GetInt32(16) }
        CanModifyGlobalSubjectCatalog = if ($reader.IsDBNull(17)) { 0 } else { $reader.GetInt32(17) }
        CanUpdateGlobalSubjectCatalog = if ($reader.IsDBNull(18)) { 0 } else { $reader.GetInt32(18) }
    }
    $reader.Dispose()

    if ($result.IsSysadmin -ne 0 -or $result.IsDbOwner -ne 0 -or
        $result.CanReadStudents -ne 1 -or $result.CanAlterStudents -ne 0 -or
        $result.CanModifyMigrationHistory -ne 0 -or
        $result.CanInsertGlobalRoles -ne 0 -or $result.CanUpdateGlobalRoles -ne 0 -or
        $result.CanAssignGlobalRoles -ne 0 -or $result.CanDeleteGlobalRoleAssignments -ne 0 -or
        $result.CanUseSuperAdminBootstrap -ne 1 -or $result.CanUpdateAuditLogs -ne 0 -or
        $result.CanDeleteAuditLogs -ne 0 -or $result.CanHardDeleteStudents -ne 0 -or
        $result.CanDeleteInstitutions -ne 0 -or $result.CanDeleteMemberships -ne 0 -or
        $result.CanModifyGlobalSubjectCatalog -ne 0 -or $result.CanUpdateGlobalSubjectCatalog -ne 0) {
        throw "The application SQL principal did not pass the least-privilege verification."
    }

    $result | Format-List
}
finally {
    $appConnection.Dispose()
}

Write-Output "EduNation application SQL principal configured and verified for database [$DatabaseName]."
Write-Output "No SQL integration-test connection variables were changed."