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
    HAS_PERMS_BY_NAME('dbo.SubjectCatalogItems', 'OBJECT', 'UPDATE') AS CanUpdateGlobalSubjectCatalog,
    HAS_PERMS_BY_NAME('dbo.StudentPayments', 'OBJECT', 'SELECT') AS CanReadPayments,
    HAS_PERMS_BY_NAME('dbo.StudentPayments', 'OBJECT', 'INSERT') AS CanInsertPayments,
    HAS_PERMS_BY_NAME('dbo.StudentPayments', 'OBJECT', 'UPDATE') AS CanUpdatePayments,
    HAS_PERMS_BY_NAME('dbo.StudentPayments', 'OBJECT', 'DELETE') AS CanDeletePayments,
    HAS_PERMS_BY_NAME('dbo.PaymentAllocations', 'OBJECT', 'SELECT') AS CanReadPaymentAllocations,
    HAS_PERMS_BY_NAME('dbo.PaymentAllocations', 'OBJECT', 'INSERT') AS CanInsertPaymentAllocations,
    HAS_PERMS_BY_NAME('dbo.PaymentAllocations', 'OBJECT', 'UPDATE') AS CanUpdatePaymentAllocations,
    HAS_PERMS_BY_NAME('dbo.PaymentAllocations', 'OBJECT', 'DELETE') AS CanDeletePaymentAllocations,
    HAS_PERMS_BY_NAME('dbo.StudentChargeAdjustments', 'OBJECT', 'SELECT') AS CanReadChargeAdjustments,
    HAS_PERMS_BY_NAME('dbo.StudentChargeAdjustments', 'OBJECT', 'INSERT') AS CanInsertChargeAdjustments,
    HAS_PERMS_BY_NAME('dbo.StudentChargeAdjustments', 'OBJECT', 'UPDATE') AS CanUpdateChargeAdjustments,
    HAS_PERMS_BY_NAME('dbo.StudentChargeAdjustments', 'OBJECT', 'DELETE') AS CanDeleteChargeAdjustments,
    HAS_PERMS_BY_NAME('dbo.CourseSchedules', 'OBJECT', 'SELECT') AS CanReadCourseSchedules,
    HAS_PERMS_BY_NAME('dbo.CourseSchedules', 'OBJECT', 'INSERT') AS CanInsertCourseSchedules,
    HAS_PERMS_BY_NAME('dbo.CourseSchedules', 'OBJECT', 'UPDATE') AS CanUpdateCourseSchedules,
    HAS_PERMS_BY_NAME('dbo.CourseSchedules', 'OBJECT', 'DELETE') AS CanDeleteCourseSchedules,
    HAS_PERMS_BY_NAME('dbo.CourseSchedules', 'OBJECT', 'ALTER') AS CanAlterCourseSchedules,
    HAS_PERMS_BY_NAME('dbo.InstitutionNotifications', 'OBJECT', 'SELECT') AS CanReadInstitutionNotifications,
    HAS_PERMS_BY_NAME('dbo.InstitutionNotifications', 'OBJECT', 'INSERT') AS CanInsertInstitutionNotifications,
    HAS_PERMS_BY_NAME('dbo.InstitutionNotifications', 'OBJECT', 'UPDATE') AS CanUpdateInstitutionNotifications,
    HAS_PERMS_BY_NAME('dbo.InstitutionNotifications', 'OBJECT', 'DELETE') AS CanDeleteInstitutionNotifications,
    HAS_PERMS_BY_NAME('dbo.InstitutionNotifications', 'OBJECT', 'ALTER') AS CanAlterInstitutionNotifications;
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
        CanReadPayments = if ($reader.IsDBNull(19)) { 0 } else { $reader.GetInt32(19) }
        CanInsertPayments = if ($reader.IsDBNull(20)) { 0 } else { $reader.GetInt32(20) }
        CanUpdatePayments = if ($reader.IsDBNull(21)) { 0 } else { $reader.GetInt32(21) }
        CanDeletePayments = if ($reader.IsDBNull(22)) { 0 } else { $reader.GetInt32(22) }
        CanReadPaymentAllocations = if ($reader.IsDBNull(23)) { 0 } else { $reader.GetInt32(23) }
        CanInsertPaymentAllocations = if ($reader.IsDBNull(24)) { 0 } else { $reader.GetInt32(24) }
        CanUpdatePaymentAllocations = if ($reader.IsDBNull(25)) { 0 } else { $reader.GetInt32(25) }
        CanDeletePaymentAllocations = if ($reader.IsDBNull(26)) { 0 } else { $reader.GetInt32(26) }
        CanReadChargeAdjustments = if ($reader.IsDBNull(27)) { 0 } else { $reader.GetInt32(27) }
        CanInsertChargeAdjustments = if ($reader.IsDBNull(28)) { 0 } else { $reader.GetInt32(28) }
        CanUpdateChargeAdjustments = if ($reader.IsDBNull(29)) { 0 } else { $reader.GetInt32(29) }
        CanDeleteChargeAdjustments = if ($reader.IsDBNull(30)) { 0 } else { $reader.GetInt32(30) }
        CanReadCourseSchedules = if ($reader.IsDBNull(31)) { 0 } else { $reader.GetInt32(31) }
        CanInsertCourseSchedules = if ($reader.IsDBNull(32)) { 0 } else { $reader.GetInt32(32) }
        CanUpdateCourseSchedules = if ($reader.IsDBNull(33)) { 0 } else { $reader.GetInt32(33) }
        CanDeleteCourseSchedules = if ($reader.IsDBNull(34)) { 0 } else { $reader.GetInt32(34) }
        CanAlterCourseSchedules = if ($reader.IsDBNull(35)) { 0 } else { $reader.GetInt32(35) }
        CanReadInstitutionNotifications = if ($reader.IsDBNull(36)) { 0 } else { $reader.GetInt32(36) }
        CanInsertInstitutionNotifications = if ($reader.IsDBNull(37)) { 0 } else { $reader.GetInt32(37) }
        CanUpdateInstitutionNotifications = if ($reader.IsDBNull(38)) { 0 } else { $reader.GetInt32(38) }
        CanDeleteInstitutionNotifications = if ($reader.IsDBNull(39)) { 0 } else { $reader.GetInt32(39) }
        CanAlterInstitutionNotifications = if ($reader.IsDBNull(40)) { 0 } else { $reader.GetInt32(40) }
    }
    $reader.Dispose()

    $readAtProbe = $appConnection.CreateCommand()
    $readAtProbe.CommandText = "UPDATE dbo.InstitutionNotifications SET ReadAt = ReadAt WHERE 1 = 0;"
    [void]$readAtProbe.ExecuteNonQuery()
    $readAtProbe.Dispose()

    $titleUpdateBlocked = $false
    $titleProbe = $appConnection.CreateCommand()
    $titleProbe.CommandText = "UPDATE dbo.InstitutionNotifications SET Title = Title WHERE 1 = 0;"
    try {
        [void]$titleProbe.ExecuteNonQuery()
    }
    catch [System.Data.SqlClient.SqlException] {
        if ($_.Exception.Number -ne 230) { throw }
        $titleUpdateBlocked = $true
    }
    finally {
        $titleProbe.Dispose()
    }
    if (-not $titleUpdateBlocked) {
        throw "The application SQL principal can update notification content outside the allowed ReadAt column."
    }

    if ($result.IsSysadmin -ne 0 -or $result.IsDbOwner -ne 0 -or
        $result.CanReadStudents -ne 1 -or $result.CanAlterStudents -ne 0 -or
        $result.CanModifyMigrationHistory -ne 0 -or
        $result.CanInsertGlobalRoles -ne 0 -or $result.CanUpdateGlobalRoles -ne 0 -or
        $result.CanAssignGlobalRoles -ne 0 -or $result.CanDeleteGlobalRoleAssignments -ne 0 -or
        $result.CanUseSuperAdminBootstrap -ne 1 -or $result.CanUpdateAuditLogs -ne 0 -or
        $result.CanDeleteAuditLogs -ne 0 -or $result.CanHardDeleteStudents -ne 0 -or
        $result.CanDeleteInstitutions -ne 0 -or $result.CanDeleteMemberships -ne 0 -or
        $result.CanModifyGlobalSubjectCatalog -ne 0 -or $result.CanUpdateGlobalSubjectCatalog -ne 0 -or
        $result.CanReadPayments -ne 1 -or $result.CanInsertPayments -ne 1 -or
        $result.CanUpdatePayments -ne 0 -or $result.CanDeletePayments -ne 0 -or
        $result.CanReadPaymentAllocations -ne 1 -or $result.CanInsertPaymentAllocations -ne 1 -or
        $result.CanUpdatePaymentAllocations -ne 0 -or $result.CanDeletePaymentAllocations -ne 0 -or
        $result.CanReadChargeAdjustments -ne 1 -or $result.CanInsertChargeAdjustments -ne 1 -or
        $result.CanUpdateChargeAdjustments -ne 0 -or $result.CanDeleteChargeAdjustments -ne 0 -or
        $result.CanReadCourseSchedules -ne 1 -or $result.CanInsertCourseSchedules -ne 1 -or
        $result.CanUpdateCourseSchedules -ne 1 -or $result.CanDeleteCourseSchedules -ne 0 -or
        $result.CanAlterCourseSchedules -ne 0 -or
        $result.CanReadInstitutionNotifications -ne 1 -or $result.CanInsertInstitutionNotifications -ne 1 -or
        $result.CanUpdateInstitutionNotifications -ne 0 -or $result.CanDeleteInstitutionNotifications -ne 0 -or
        $result.CanAlterInstitutionNotifications -ne 0) {
        throw "The application SQL principal did not pass the least-privilege verification."
    }

    $result | Format-List
}
finally {
    $appConnection.Dispose()
}

Write-Output "EduNation application SQL principal configured and verified for database [$DatabaseName]."
Write-Output "No SQL integration-test connection variables were changed."