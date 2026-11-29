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
$defaultDatabaseSql = if ($DatabaseName -eq "EduNation") { "ALTER LOGIN [edunation_app] WITH DEFAULT_DATABASE = [EduNation];" } else { "" }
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
$setupSql = @"
IF SUSER_ID(N'edunation_app') IS NULL
BEGIN
    DECLARE @createLoginSql nvarchar(max) =
        N'CREATE LOGIN [edunation_app] WITH PASSWORD = N''$escapedPassword'', CHECK_POLICY = ON, CHECK_EXPIRATION = OFF, DEFAULT_DATABASE = [EduNation]';
    EXEC sys.sp_executesql @createLoginSql;
END
ELSE
BEGIN
    -- Preserve the existing secret: this setup script must never rotate the runtime password.
    ALTER LOGIN [edunation_app] ENABLE;
    $defaultDatabaseSql
END;

IF IS_SRVROLEMEMBER(N'sysadmin', N'edunation_app') = 1
    THROW 51000, 'The application login must not be a sysadmin.', 1;

USE [$escapedDatabaseName];

IF DATABASE_PRINCIPAL_ID(N'edunation_app') IS NULL
    CREATE USER [edunation_app] FOR LOGIN [edunation_app] WITH DEFAULT_SCHEMA = [dbo];

IF DATABASE_PRINCIPAL_ID(N'edunation_app_role') IS NULL
    CREATE ROLE [edunation_app_role] AUTHORIZATION [dbo];

IF NOT EXISTS
(
    SELECT 1
    FROM sys.database_role_members rm
    INNER JOIN sys.database_principals r ON r.principal_id = rm.role_principal_id
    INNER JOIN sys.database_principals m ON m.principal_id = rm.member_principal_id
    WHERE r.name = N'edunation_app_role'
      AND m.name = N'edunation_app'
)
    ALTER ROLE [edunation_app_role] ADD MEMBER [edunation_app];

GRANT CONNECT TO [edunation_app_role];
GRANT SELECT ON OBJECT::[Security].[fn_TenantInstitutionPredicate] TO [edunation_app_role];

GRANT SELECT, INSERT, UPDATE, DELETE ON OBJECT::[dbo].[AcademicPeriods] TO [edunation_app_role];
GRANT SELECT ON OBJECT::[dbo].[AspNetRoleClaims] TO [edunation_app_role];
GRANT SELECT ON OBJECT::[dbo].[AspNetRoles] TO [edunation_app_role];
GRANT SELECT, INSERT, UPDATE, DELETE ON OBJECT::[dbo].[AspNetUserClaims] TO [edunation_app_role];
GRANT SELECT, INSERT, UPDATE, DELETE ON OBJECT::[dbo].[AspNetUserLogins] TO [edunation_app_role];
GRANT SELECT ON OBJECT::[dbo].[AspNetUserRoles] TO [edunation_app_role];
REVOKE INSERT, UPDATE, DELETE ON OBJECT::[dbo].[AspNetRoleClaims] FROM [edunation_app_role];
REVOKE INSERT, UPDATE, DELETE ON OBJECT::[dbo].[AspNetRoles] FROM [edunation_app_role];
REVOKE INSERT, UPDATE, DELETE ON OBJECT::[dbo].[AspNetUserRoles] FROM [edunation_app_role];

-- Global SuperAdmin role assignment is performed only through this owner-executed, one-purpose procedure.
EXEC(N'
CREATE OR ALTER PROCEDURE [Security].[AssignSuperAdminRole]
    @UserId nvarchar(450)
WITH EXECUTE AS OWNER
AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM dbo.AspNetUsers WHERE Id = @UserId)
        THROW 51001, ''The bootstrap user does not exist.'', 1;
    IF EXISTS
    (
        SELECT 1
        FROM dbo.AspNetUserRoles existingAssignment
        INNER JOIN dbo.AspNetRoles existingRole ON existingRole.Id = existingAssignment.RoleId
        WHERE existingRole.NormalizedName = N''SUPERADMIN''
    )
        THROW 51002, ''SuperAdmin bootstrap is permanently closed.'', 1;

    DECLARE @RoleId nvarchar(450);
    SELECT @RoleId = Id FROM dbo.AspNetRoles WHERE NormalizedName = N''SUPERADMIN'';
    IF @RoleId IS NULL
    BEGIN
        SET @RoleId = CONVERT(nvarchar(450), NEWID());
        INSERT INTO dbo.AspNetRoles (Id, Name, NormalizedName, ConcurrencyStamp)
        VALUES (@RoleId, N''SuperAdmin'', N''SUPERADMIN'', CONVERT(nvarchar(36), NEWID()));
    END;

    IF NOT EXISTS (SELECT 1 FROM dbo.AspNetUserRoles WHERE UserId = @UserId AND RoleId = @RoleId)
        INSERT INTO dbo.AspNetUserRoles (UserId, RoleId) VALUES (@UserId, @RoleId);
END;');
GRANT EXECUTE ON OBJECT::[Security].[AssignSuperAdminRole] TO [edunation_app_role];
GRANT SELECT, INSERT, UPDATE, DELETE ON OBJECT::[dbo].[AspNetUsers] TO [edunation_app_role];
GRANT SELECT, INSERT, UPDATE, DELETE ON OBJECT::[dbo].[AspNetUserTokens] TO [edunation_app_role];
GRANT SELECT, INSERT, UPDATE, DELETE ON OBJECT::[dbo].[Attendances] TO [edunation_app_role];
GRANT SELECT, INSERT, UPDATE, DELETE ON OBJECT::[dbo].[Courses] TO [edunation_app_role];
GRANT SELECT, INSERT, UPDATE, DELETE ON OBJECT::[dbo].[CourseSections] TO [edunation_app_role];
GRANT SELECT, INSERT, UPDATE, DELETE ON OBJECT::[dbo].[Enrollments] TO [edunation_app_role];
GRANT SELECT, INSERT, UPDATE, DELETE ON OBJECT::[dbo].[Evaluations] TO [edunation_app_role];
GRANT SELECT, INSERT, UPDATE, DELETE ON OBJECT::[dbo].[Grades] TO [edunation_app_role];
GRANT SELECT, INSERT, UPDATE, DELETE ON OBJECT::[dbo].[Institutions] TO [edunation_app_role];
GRANT SELECT, INSERT, UPDATE, DELETE ON OBJECT::[dbo].[Students] TO [edunation_app_role];
GRANT SELECT, INSERT, UPDATE, DELETE ON OBJECT::[dbo].[Teachers] TO [edunation_app_role];
GRANT SELECT, INSERT, UPDATE, DELETE ON OBJECT::[dbo].[UserInstitutions] TO [edunation_app_role];
GRANT SELECT, INSERT, UPDATE, DELETE ON OBJECT::[dbo].[InstitutionInvitations] TO [edunation_app_role];
GRANT SELECT, INSERT, UPDATE, DELETE ON OBJECT::[dbo].[EmailOutboxMessages] TO [edunation_app_role];
GRANT SELECT, INSERT, UPDATE, DELETE ON OBJECT::[dbo].[InstitutionRolePermissions] TO [edunation_app_role];
GRANT SELECT, INSERT, UPDATE, DELETE ON OBJECT::[dbo].[InstitutionRoles] TO [edunation_app_role];
GRANT SELECT ON OBJECT::[dbo].[PermissionDefinitions] TO [edunation_app_role];
GRANT SELECT, INSERT, UPDATE, DELETE ON OBJECT::[dbo].[RefreshTokens] TO [edunation_app_role];
GRANT SELECT, INSERT, UPDATE, DELETE ON OBJECT::[dbo].[UserInstitutionRoles] TO [edunation_app_role];
GRANT SELECT, INSERT, UPDATE, DELETE ON OBJECT::[dbo].[SuperAdminAccessGrants] TO [edunation_app_role];
GRANT SELECT, INSERT ON OBJECT::[dbo].[SuperAdminAuditLogs] TO [edunation_app_role];
GRANT SELECT ON OBJECT::[dbo].[EducationLevelDefinitions] TO [edunation_app_role];
GRANT SELECT ON OBJECT::[dbo].[SubjectCatalogItems] TO [edunation_app_role];
GRANT SELECT, INSERT, UPDATE ON OBJECT::[dbo].[Campuses] TO [edunation_app_role];
GRANT SELECT, INSERT, UPDATE ON OBJECT::[dbo].[EducationGrades] TO [edunation_app_role];
GRANT SELECT, INSERT, UPDATE ON OBJECT::[dbo].[InstitutionEducationLevels] TO [edunation_app_role];
GRANT SELECT, INSERT, UPDATE ON OBJECT::[dbo].[InstitutionSubjects] TO [edunation_app_role];
GRANT SELECT, INSERT, UPDATE ON OBJECT::[dbo].[Guardians] TO [edunation_app_role];
GRANT SELECT, INSERT, UPDATE ON OBJECT::[dbo].[StudentGuardians] TO [edunation_app_role];
GRANT SELECT, INSERT ON OBJECT::[dbo].[StudentTransfers] TO [edunation_app_role];
GRANT SELECT, INSERT ON OBJECT::[dbo].[EnrollmentHistories] TO [edunation_app_role];
GRANT SELECT, INSERT ON OBJECT::[dbo].[AuditLogs] TO [edunation_app_role];
GRANT SELECT, INSERT, UPDATE ON OBJECT::[dbo].[AttendanceSessions] TO [edunation_app_role];
GRANT SELECT, INSERT, UPDATE ON OBJECT::[dbo].[SubjectCatalogRequests] TO [edunation_app_role];

-- Academic and audit history is soft-deactivated or append-only; the runtime principal must not hard-delete it.
REVOKE DELETE ON OBJECT::[dbo].[AcademicPeriods] FROM [edunation_app_role];
REVOKE DELETE ON OBJECT::[dbo].[Attendances] FROM [edunation_app_role];
REVOKE DELETE ON OBJECT::[dbo].[AttendanceSessions] FROM [edunation_app_role];
REVOKE DELETE ON OBJECT::[dbo].[Campuses] FROM [edunation_app_role];
REVOKE DELETE ON OBJECT::[dbo].[Courses] FROM [edunation_app_role];
REVOKE DELETE ON OBJECT::[dbo].[CourseSections] FROM [edunation_app_role];
REVOKE DELETE ON OBJECT::[dbo].[Enrollments] FROM [edunation_app_role];
REVOKE DELETE ON OBJECT::[dbo].[EnrollmentHistories] FROM [edunation_app_role];
REVOKE DELETE ON OBJECT::[dbo].[Evaluations] FROM [edunation_app_role];
REVOKE DELETE ON OBJECT::[dbo].[Grades] FROM [edunation_app_role];
REVOKE DELETE ON OBJECT::[dbo].[Guardians] FROM [edunation_app_role];
REVOKE DELETE ON OBJECT::[dbo].[InstitutionEducationLevels] FROM [edunation_app_role];
REVOKE DELETE ON OBJECT::[dbo].[EducationGrades] FROM [edunation_app_role];
REVOKE DELETE ON OBJECT::[dbo].[InstitutionSubjects] FROM [edunation_app_role];
REVOKE INSERT, UPDATE, DELETE ON OBJECT::[dbo].[SubjectCatalogItems] FROM [edunation_app_role];
REVOKE DELETE ON OBJECT::[dbo].[SubjectCatalogRequests] FROM [edunation_app_role];
REVOKE DELETE ON OBJECT::[dbo].[Students] FROM [edunation_app_role];
REVOKE DELETE ON OBJECT::[dbo].[StudentGuardians] FROM [edunation_app_role];
REVOKE DELETE ON OBJECT::[dbo].[StudentTransfers] FROM [edunation_app_role];
REVOKE DELETE ON OBJECT::[dbo].[Teachers] FROM [edunation_app_role];
REVOKE UPDATE, DELETE ON OBJECT::[dbo].[AuditLogs] FROM [edunation_app_role];
REVOKE UPDATE, DELETE ON OBJECT::[dbo].[EnrollmentHistories] FROM [edunation_app_role];
REVOKE UPDATE, DELETE ON OBJECT::[dbo].[StudentTransfers] FROM [edunation_app_role];
REVOKE DELETE ON OBJECT::[dbo].[Institutions] FROM [edunation_app_role];
REVOKE DELETE ON OBJECT::[dbo].[UserInstitutions] FROM [edunation_app_role];
REVOKE DELETE ON OBJECT::[dbo].[InstitutionInvitations] FROM [edunation_app_role];
REVOKE DELETE ON OBJECT::[dbo].[InstitutionRoles] FROM [edunation_app_role];
REVOKE DELETE ON OBJECT::[dbo].[SuperAdminAccessGrants] FROM [edunation_app_role];
REVOKE DELETE ON OBJECT::[dbo].[RefreshTokens] FROM [edunation_app_role];
REVOKE DELETE ON OBJECT::[dbo].[AspNetUsers] FROM [edunation_app_role];
"@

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
