using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EduNation.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class EnforceMfaForSensitiveInstitutionSessions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                ;WITH SensitiveUsers AS
                (
                    SELECT DISTINCT assignment.UserId
                    FROM dbo.UserInstitutionRoles AS assignment
                    INNER JOIN dbo.InstitutionRolePermissions AS permission
                        ON permission.InstitutionId = assignment.InstitutionId
                       AND permission.InstitutionRoleId = assignment.InstitutionRoleId
                    WHERE permission.PermissionCode <> N'courses.read'

                    UNION

                    SELECT membership.UserId
                    FROM dbo.UserInstitutions AS membership
                    WHERE UPPER(membership.Role) IN (N'OWNER', N'ADMIN', N'COORDINATOR')
                      AND NOT EXISTS (
                          SELECT 1 FROM dbo.UserInstitutionRoles AS assignment
                          WHERE assignment.UserId = membership.UserId
                            AND assignment.InstitutionId = membership.InstitutionId)

                    UNION

                    SELECT userRole.UserId
                    FROM dbo.AspNetUserRoles AS userRole
                    INNER JOIN dbo.AspNetRoles AS appRole ON appRole.Id = userRole.RoleId
                    WHERE appRole.NormalizedName = N'SUPERADMIN'
                )
                UPDATE appUser
                SET SecurityStamp = CONVERT(nvarchar(36), NEWID())
                FROM dbo.AspNetUsers AS appUser
                INNER JOIN SensitiveUsers AS sensitive ON sensitive.UserId = appUser.Id;

                ;WITH SensitiveUsers AS
                (
                    SELECT DISTINCT assignment.UserId
                    FROM dbo.UserInstitutionRoles AS assignment
                    INNER JOIN dbo.InstitutionRolePermissions AS permission
                        ON permission.InstitutionId = assignment.InstitutionId
                       AND permission.InstitutionRoleId = assignment.InstitutionRoleId
                    WHERE permission.PermissionCode <> N'courses.read'

                    UNION

                    SELECT membership.UserId
                    FROM dbo.UserInstitutions AS membership
                    WHERE UPPER(membership.Role) IN (N'OWNER', N'ADMIN', N'COORDINATOR')
                      AND NOT EXISTS (
                          SELECT 1 FROM dbo.UserInstitutionRoles AS assignment
                          WHERE assignment.UserId = membership.UserId
                            AND assignment.InstitutionId = membership.InstitutionId)

                    UNION

                    SELECT userRole.UserId
                    FROM dbo.AspNetUserRoles AS userRole
                    INNER JOIN dbo.AspNetRoles AS appRole ON appRole.Id = userRole.RoleId
                    WHERE appRole.NormalizedName = N'SUPERADMIN'
                )
                UPDATE refreshToken
                SET RevokedAt = SYSUTCDATETIME()
                FROM dbo.RefreshTokens AS refreshToken
                INNER JOIN SensitiveUsers AS sensitive ON sensitive.UserId = refreshToken.UserId
                WHERE refreshToken.RevokedAt IS NULL;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
