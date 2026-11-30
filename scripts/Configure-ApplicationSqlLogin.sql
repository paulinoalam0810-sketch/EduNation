IF SUSER_ID(N'edunation_app') IS NULL
BEGIN
    DECLARE @createLoginSql nvarchar(max) =
        N'CREATE LOGIN [edunation_app] WITH PASSWORD = N''$(ApplicationPassword)'', CHECK_POLICY = ON, CHECK_EXPIRATION = OFF, DEFAULT_DATABASE = [EduNation]';
    EXEC sys.sp_executesql @createLoginSql;
END
ELSE
BEGIN
    -- Preserve the existing secret: this setup script must never rotate the runtime password.
    ALTER LOGIN [edunation_app] ENABLE;
    IF $(SetDefaultDatabase) = 1
        ALTER LOGIN [edunation_app] WITH DEFAULT_DATABASE = [EduNation];
END;

IF IS_SRVROLEMEMBER(N'sysadmin', N'edunation_app') = 1
    THROW 51000, 'The application login must not be a sysadmin.', 1;

USE [$(DatabaseName)];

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

-- Financial records are tenant-scoped. Charges and fee concepts may be updated, but receipts,
-- allocations and approved adjustments are append-only and cannot be edited or removed.
GRANT SELECT, INSERT, UPDATE ON OBJECT::[dbo].[FeeConcepts] TO [edunation_app_role];
GRANT SELECT, INSERT, UPDATE ON OBJECT::[dbo].[InstitutionFinanceSettings] TO [edunation_app_role];
GRANT SELECT, INSERT, UPDATE ON OBJECT::[dbo].[StudentCharges] TO [edunation_app_role];
GRANT SELECT, INSERT ON OBJECT::[dbo].[StudentChargeAdjustments] TO [edunation_app_role];
GRANT SELECT, INSERT ON OBJECT::[dbo].[StudentPayments] TO [edunation_app_role];
GRANT SELECT, INSERT ON OBJECT::[dbo].[PaymentAllocations] TO [edunation_app_role];

REVOKE DELETE ON OBJECT::[dbo].[FeeConcepts] FROM [edunation_app_role];
REVOKE DELETE ON OBJECT::[dbo].[InstitutionFinanceSettings] FROM [edunation_app_role];
REVOKE DELETE ON OBJECT::[dbo].[StudentCharges] FROM [edunation_app_role];
REVOKE UPDATE, DELETE ON OBJECT::[dbo].[StudentChargeAdjustments] FROM [edunation_app_role];
REVOKE UPDATE, DELETE ON OBJECT::[dbo].[StudentPayments] FROM [edunation_app_role];
REVOKE UPDATE, DELETE ON OBJECT::[dbo].[PaymentAllocations] FROM [edunation_app_role];
GRANT SELECT, INSERT, UPDATE ON OBJECT::[dbo].[CourseSchedules] TO [edunation_app_role];
REVOKE DELETE ON OBJECT::[dbo].[CourseSchedules] FROM [edunation_app_role];
GRANT SELECT, INSERT ON OBJECT::[dbo].[InstitutionNotifications] TO [edunation_app_role];
GRANT UPDATE ([ReadAt]) ON OBJECT::[dbo].[InstitutionNotifications] TO [edunation_app_role];
REVOKE DELETE ON OBJECT::[dbo].[InstitutionNotifications] FROM [edunation_app_role];
