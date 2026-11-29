using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EduNation.Infrastructure.Migrations;

public partial class SeedAndSecureInstitutionAuthorization : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            INSERT INTO [dbo].[PermissionDefinitions] ([Code], [Name], [Category], [Description])
            VALUES
            (N'institution.members.read', N'View institution members', N'Institution', NULL),
            (N'institution.members.manage', N'Manage institution members', N'Institution', NULL),
            (N'roles.read', N'View roles and permissions', N'Security', NULL),
            (N'roles.manage', N'Manage roles and permissions', N'Security', NULL),
            (N'students.read', N'View students', N'Academic', N'Allows institution-wide access to student records.'),
            (N'students.manage', N'Manage students', N'Academic', NULL),
            (N'teachers.read', N'View teachers', N'Academic', NULL),
            (N'teachers.manage', N'Manage teachers', N'Academic', NULL),
            (N'courses.read', N'View courses and sections', N'Academic', NULL),
            (N'courses.manage', N'Manage courses and sections', N'Academic', NULL),
            (N'enrollments.read', N'View enrollments', N'Academic', N'Allows institution-wide access to enrollment records.'),
            (N'enrollments.manage', N'Manage enrollments', N'Academic', NULL),
            (N'attendance.read', N'View attendance', N'Academic', N'Allows institution-wide access to attendance records.'),
            (N'attendance.manage', N'Manage attendance', N'Academic', NULL),
            (N'grades.read', N'View grades', N'Academic', N'Allows institution-wide access to student grades.'),
            (N'grades.manage', N'Manage grades', N'Academic', NULL),
            (N'academic-periods.read', N'View academic periods', N'Academic', NULL),
            (N'academic-periods.manage', N'Manage academic periods', N'Academic', NULL),
            (N'audit.read', N'View audit history', N'Security', NULL);

            INSERT INTO [dbo].[InstitutionRoles]
                ([Id], [InstitutionId], [Name], [NormalizedName], [Description], [IsSystem], [IsActive], [CreatedAt])
            SELECT NEWID(), i.[Id], roleData.[Name], UPPER(roleData.[Name]), NULL, 1, 1, SYSUTCDATETIME()
            FROM [dbo].[Institutions] i
            CROSS JOIN (VALUES
                (N'Owner'), (N'Admin'), (N'Coordinator'),
                (N'Teacher'), (N'Student'), (N'Guardian')
            ) roleData([Name])
            WHERE NOT EXISTS
            (
                SELECT 1 FROM [dbo].[InstitutionRoles] existing
                WHERE existing.[InstitutionId] = i.[Id]
                  AND existing.[NormalizedName] = UPPER(roleData.[Name])
            );

            INSERT INTO [dbo].[UserInstitutionRoles] ([UserId], [InstitutionId], [InstitutionRoleId])
            SELECT ui.[UserId], ui.[InstitutionId], role.[Id]
            FROM [dbo].[UserInstitutions] ui
            CROSS APPLY
            (
                SELECT CASE WHEN EXISTS
                (
                    SELECT 1 FROM [dbo].[InstitutionRoles] candidate
                    WHERE candidate.[InstitutionId] = ui.[InstitutionId]
                      AND candidate.[NormalizedName] = UPPER(ui.[Role])
                ) THEN UPPER(ui.[Role]) ELSE N'STUDENT' END AS [RoleName]
            ) legacyRole
            INNER JOIN [dbo].[InstitutionRoles] role
                ON role.[InstitutionId] = ui.[InstitutionId]
               AND role.[NormalizedName] = legacyRole.[RoleName]
            WHERE NOT EXISTS
            (
                SELECT 1 FROM [dbo].[UserInstitutionRoles] existing
                WHERE existing.[UserId] = ui.[UserId]
                  AND existing.[InstitutionId] = ui.[InstitutionId]
                  AND existing.[InstitutionRoleId] = role.[Id]
            );

            INSERT INTO [dbo].[InstitutionRolePermissions]
                ([InstitutionId], [InstitutionRoleId], [PermissionCode])
            SELECT role.[InstitutionId], role.[Id], permission.[Code]
            FROM [dbo].[InstitutionRoles] role
            CROSS JOIN [dbo].[PermissionDefinitions] permission
            WHERE
            (
                role.[NormalizedName] IN (N'OWNER', N'ADMIN')
                OR (role.[NormalizedName] = N'COORDINATOR' AND permission.[Code] IN
                    (N'students.read', N'teachers.read', N'courses.read', N'enrollments.read',
                     N'attendance.read', N'attendance.manage', N'grades.read', N'academic-periods.read'))
                OR (role.[NormalizedName] = N'TEACHER' AND permission.[Code] IN
                    (N'courses.read'))
            )
            AND NOT EXISTS
            (
                SELECT 1 FROM [dbo].[InstitutionRolePermissions] existing
                WHERE existing.[InstitutionId] = role.[InstitutionId]
                  AND existing.[InstitutionRoleId] = role.[Id]
                  AND existing.[PermissionCode] = permission.[Code]
            );
            """);

        migrationBuilder.Sql("""
            ALTER SECURITY POLICY [Security].[TenantIsolationPolicy]
                ADD FILTER PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionRoles],
                ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionRoles] AFTER INSERT,
                ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionRoles] AFTER UPDATE,
                ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionRoles] BEFORE UPDATE,
                ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionRoles] BEFORE DELETE,

                ADD FILTER PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionInvitations],
                ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionInvitations] AFTER INSERT,
                ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionInvitations] AFTER UPDATE,
                ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionInvitations] BEFORE UPDATE,
                ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionInvitations] BEFORE DELETE,

                ADD FILTER PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[UserInstitutionRoles],
                ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[UserInstitutionRoles] AFTER INSERT,
                ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[UserInstitutionRoles] AFTER UPDATE,
                ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[UserInstitutionRoles] BEFORE UPDATE,
                ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[UserInstitutionRoles] BEFORE DELETE,

                ADD FILTER PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionRolePermissions],
                ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionRolePermissions] AFTER INSERT,
                ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionRolePermissions] AFTER UPDATE,
                ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionRolePermissions] BEFORE UPDATE,
                ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionRolePermissions] BEFORE DELETE;
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            ALTER SECURITY POLICY [Security].[TenantIsolationPolicy]
                DROP FILTER PREDICATE ON [dbo].[InstitutionRoles],
                DROP BLOCK PREDICATE ON [dbo].[InstitutionRoles] AFTER INSERT,
                DROP BLOCK PREDICATE ON [dbo].[InstitutionRoles] AFTER UPDATE,
                DROP BLOCK PREDICATE ON [dbo].[InstitutionRoles] BEFORE UPDATE,
                DROP BLOCK PREDICATE ON [dbo].[InstitutionRoles] BEFORE DELETE,

                DROP FILTER PREDICATE ON [dbo].[InstitutionInvitations],
                DROP BLOCK PREDICATE ON [dbo].[InstitutionInvitations] AFTER INSERT,
                DROP BLOCK PREDICATE ON [dbo].[InstitutionInvitations] AFTER UPDATE,
                DROP BLOCK PREDICATE ON [dbo].[InstitutionInvitations] BEFORE UPDATE,
                DROP BLOCK PREDICATE ON [dbo].[InstitutionInvitations] BEFORE DELETE,

                DROP FILTER PREDICATE ON [dbo].[UserInstitutionRoles],
                DROP BLOCK PREDICATE ON [dbo].[UserInstitutionRoles] AFTER INSERT,
                DROP BLOCK PREDICATE ON [dbo].[UserInstitutionRoles] AFTER UPDATE,
                DROP BLOCK PREDICATE ON [dbo].[UserInstitutionRoles] BEFORE UPDATE,
                DROP BLOCK PREDICATE ON [dbo].[UserInstitutionRoles] BEFORE DELETE,

                DROP FILTER PREDICATE ON [dbo].[InstitutionRolePermissions],
                DROP BLOCK PREDICATE ON [dbo].[InstitutionRolePermissions] AFTER INSERT,
                DROP BLOCK PREDICATE ON [dbo].[InstitutionRolePermissions] AFTER UPDATE,
                DROP BLOCK PREDICATE ON [dbo].[InstitutionRolePermissions] BEFORE UPDATE,
                DROP BLOCK PREDICATE ON [dbo].[InstitutionRolePermissions] BEFORE DELETE;

            DELETE FROM [dbo].[InstitutionRolePermissions];
            DELETE FROM [dbo].[UserInstitutionRoles];
            DELETE FROM [dbo].[InstitutionRoles] WHERE [IsSystem] = 1;
            DELETE FROM [dbo].[PermissionDefinitions];
            """);
    }
}
