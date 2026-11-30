using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EduNation.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Stage7PrivacyManagementPermission : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF NOT EXISTS (SELECT 1 FROM dbo.PermissionDefinitions WHERE Code = N'privacy.manage')
                    INSERT INTO dbo.PermissionDefinitions(Code, Name, Category, Description)
                    VALUES (N'privacy.manage', N'Gestionar privacidad y retención', N'Privacidad',
                        N'Revisar solicitudes de privacidad y configurar las políticas de retención de la institución.');

                INSERT INTO dbo.InstitutionRolePermissions(InstitutionId, InstitutionRoleId, PermissionCode)
                SELECT role.InstitutionId, role.Id, N'privacy.manage'
                FROM dbo.InstitutionRoles role
                WHERE role.IsActive = 1
                  AND role.NormalizedName IN (N'OWNER', N'ADMIN')
                  AND NOT EXISTS (
                      SELECT 1 FROM dbo.InstitutionRolePermissions existing
                      WHERE existing.InstitutionId = role.InstitutionId
                        AND existing.InstitutionRoleId = role.Id
                        AND existing.PermissionCode = N'privacy.manage');
                """);

        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DELETE FROM dbo.InstitutionRolePermissions WHERE PermissionCode = N'privacy.manage';
                DELETE FROM dbo.PermissionDefinitions WHERE Code = N'privacy.manage';
                """);

        }
    }
}
