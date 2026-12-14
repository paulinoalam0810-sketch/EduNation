using EduNation.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EduNation.Infrastructure.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261214190000_ProvisionRolesForExistingInstitutionMemberships")]
public sealed class ProvisionRolesForExistingInstitutionMemberships : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            SET XACT_ABORT ON;

            IF EXISTS
            (
                SELECT 1
                FROM [dbo].[UserInstitutions] membership
                WHERE UPPER(LTRIM(RTRIM(membership.[Role]))) NOT IN
                    (N'OWNER', N'ADMIN', N'COORDINATOR', N'TEACHER', N'STUDENT', N'GUARDIAN', N'PARENT')
            )
                THROW 51020, 'Role provisioning stopped: an existing institution membership has an unsupported legacy role.', 1;

            ALTER SECURITY POLICY [Security].[TenantIsolationPolicy] WITH (STATE = OFF);

            INSERT INTO [dbo].[InstitutionRoles]
                ([Id], [InstitutionId], [Name], [NormalizedName], [Description], [IsSystem], [IsActive], [CreatedAt])
            SELECT NEWID(), institution.[Id], role.[Name], UPPER(role.[Name]), NULL, 1, 1, SYSUTCDATETIME()
            FROM [dbo].[Institutions] institution
            CROSS JOIN (VALUES
                (N'Owner'), (N'Admin'), (N'Coordinator'), (N'Teacher'), (N'Student'), (N'Guardian')
            ) role([Name])
            WHERE NOT EXISTS
            (
                SELECT 1 FROM [dbo].[InstitutionRoles] existing
                WHERE existing.[InstitutionId] = institution.[Id]
                  AND existing.[NormalizedName] = UPPER(role.[Name])
            );

            INSERT INTO [dbo].[InstitutionRolePermissions]
                ([InstitutionId], [InstitutionRoleId], [PermissionCode])
            SELECT role.[InstitutionId], role.[Id], permission.[Code]
            FROM [dbo].[InstitutionRoles] role
            CROSS JOIN [dbo].[PermissionDefinitions] permission
            WHERE role.[NormalizedName] IN (N'OWNER', N'ADMIN')
              AND NOT EXISTS
              (
                  SELECT 1 FROM [dbo].[InstitutionRolePermissions] existing
                  WHERE existing.[InstitutionId] = role.[InstitutionId]
                    AND existing.[InstitutionRoleId] = role.[Id]
                    AND existing.[PermissionCode] = permission.[Code]
              );

            INSERT INTO [dbo].[InstitutionRolePermissions]
                ([InstitutionId], [InstitutionRoleId], [PermissionCode])
            SELECT role.[InstitutionId], role.[Id], permission.[Code]
            FROM [dbo].[InstitutionRoles] role
            JOIN [dbo].[PermissionDefinitions] permission
              ON permission.[Code] IN
                (N'students.read', N'teachers.read', N'courses.read', N'enrollments.read',
                 N'attendance.read', N'attendance.manage', N'grades.read', N'academic-periods.read',
                 N'finance.read', N'finance.charges.manage', N'finance.payments.record',
                 N'messages.read', N'messages.send')
            WHERE role.[NormalizedName] = N'COORDINATOR'
              AND NOT EXISTS
              (
                  SELECT 1 FROM [dbo].[InstitutionRolePermissions] existing
                  WHERE existing.[InstitutionId] = role.[InstitutionId]
                    AND existing.[InstitutionRoleId] = role.[Id]
                    AND existing.[PermissionCode] = permission.[Code]
              );

            INSERT INTO [dbo].[InstitutionRolePermissions]
                ([InstitutionId], [InstitutionRoleId], [PermissionCode])
            SELECT role.[InstitutionId], role.[Id], permission.[Code]
            FROM [dbo].[InstitutionRoles] role
            JOIN [dbo].[PermissionDefinitions] permission ON permission.[Code] = N'courses.read'
            WHERE role.[NormalizedName] = N'TEACHER'
              AND NOT EXISTS
              (
                  SELECT 1 FROM [dbo].[InstitutionRolePermissions] existing
                  WHERE existing.[InstitutionId] = role.[InstitutionId]
                    AND existing.[InstitutionRoleId] = role.[Id]
                    AND existing.[PermissionCode] = permission.[Code]
              );

            INSERT INTO [dbo].[InstitutionRolePermissions]
                ([InstitutionId], [InstitutionRoleId], [PermissionCode])
            SELECT role.[InstitutionId], role.[Id], permission.[Code]
            FROM [dbo].[InstitutionRoles] role
            JOIN [dbo].[PermissionDefinitions] permission
              ON permission.[Code] IN (N'messages.read', N'messages.send')
            WHERE role.[NormalizedName] IN (N'OWNER', N'ADMIN', N'COORDINATOR', N'TEACHER')
              AND NOT EXISTS
              (
                  SELECT 1 FROM [dbo].[InstitutionRolePermissions] existing
                  WHERE existing.[InstitutionId] = role.[InstitutionId]
                    AND existing.[InstitutionRoleId] = role.[Id]
                    AND existing.[PermissionCode] = permission.[Code]
              );

            INSERT INTO [dbo].[UserInstitutionRoles]
                ([UserId], [InstitutionId], [InstitutionRoleId])
            SELECT membership.[UserId], membership.[InstitutionId], role.[Id]
            FROM [dbo].[UserInstitutions] membership
            JOIN [dbo].[InstitutionRoles] role
              ON role.[InstitutionId] = membership.[InstitutionId]
             AND role.[NormalizedName] = CASE UPPER(LTRIM(RTRIM(membership.[Role])))
                    WHEN N'PARENT' THEN N'GUARDIAN'
                    ELSE UPPER(LTRIM(RTRIM(membership.[Role])))
                END
            WHERE NOT EXISTS
            (
                SELECT 1 FROM [dbo].[UserInstitutionRoles] existing
                WHERE existing.[UserId] = membership.[UserId]
                  AND existing.[InstitutionId] = membership.[InstitutionId]
            );

            IF EXISTS
            (
                SELECT 1 FROM [dbo].[UserInstitutions] membership
                WHERE NOT EXISTS
                (
                    SELECT 1 FROM [dbo].[UserInstitutionRoles] assignment
                    WHERE assignment.[UserId] = membership.[UserId]
                      AND assignment.[InstitutionId] = membership.[InstitutionId]
                )
            )
                THROW 51021, 'Role provisioning stopped: one or more institution memberships remain without a role assignment.', 1;

            ALTER SECURITY POLICY [Security].[TenantIsolationPolicy] WITH (STATE = ON);
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // Intentionally irreversible: removing role rows could erase role assignments or permissions
        // that administrators changed after this backfill was applied.
    }
}
