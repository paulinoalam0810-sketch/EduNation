using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EduNation.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Stage6PrivacyAndDataRetention : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "InstitutionDataRetentionPolicies",
                columns: table => new
                {
                    InstitutionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AcademicRecordsRetentionYears = table.Column<int>(type: "int", nullable: true),
                    FinancialRecordsRetentionYears = table.Column<int>(type: "int", nullable: true),
                    DocumentRetentionYears = table.Column<int>(type: "int", nullable: true),
                    InactiveAccountRetentionDays = table.Column<int>(type: "int", nullable: true),
                    PolicyNotes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    UpdatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InstitutionDataRetentionPolicies", x => x.InstitutionId);
                    table.ForeignKey(
                        name: "FK_InstitutionDataRetentionPolicies_Institutions_InstitutionId",
                        column: x => x.InstitutionId,
                        principalTable: "Institutions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PrivacyRequests",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InstitutionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RequesterUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    Type = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    ResolutionNote = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    ReviewedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    RequestedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ReviewedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PrivacyRequests", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PrivacyRequests_Institutions_InstitutionId",
                        column: x => x.InstitutionId,
                        principalTable: "Institutions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PrivacyRequests_InstitutionId_RequesterUserId_RequestedAt",
                table: "PrivacyRequests",
                columns: new[] { "InstitutionId", "RequesterUserId", "RequestedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_PrivacyRequests_InstitutionId_Status_RequestedAt",
                table: "PrivacyRequests",
                columns: new[] { "InstitutionId", "Status", "RequestedAt" });

            migrationBuilder.Sql("""
                EXEC(N'ALTER SECURITY POLICY [Security].[TenantIsolationPolicy]
                    ADD FILTER PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[PrivacyRequests],
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[PrivacyRequests] AFTER INSERT,
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[PrivacyRequests] AFTER UPDATE,
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[PrivacyRequests] BEFORE UPDATE,
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[PrivacyRequests] BEFORE DELETE,
                    ADD FILTER PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionDataRetentionPolicies],
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionDataRetentionPolicies] AFTER INSERT,
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionDataRetentionPolicies] AFTER UPDATE,
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionDataRetentionPolicies] BEFORE UPDATE,
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionDataRetentionPolicies] BEFORE DELETE;');
                EXEC(N'GRANT SELECT, INSERT ON OBJECT::[dbo].[PrivacyRequests] TO [edunation_app_role];');
                EXEC(N'GRANT UPDATE ([Status], [ResolutionNote], [ReviewedByUserId], [ReviewedAt]) ON OBJECT::[dbo].[PrivacyRequests] TO [edunation_app_role];');
                EXEC(N'GRANT SELECT, INSERT, UPDATE ON OBJECT::[dbo].[InstitutionDataRetentionPolicies] TO [edunation_app_role];');
                IF NOT EXISTS (SELECT 1 FROM dbo.PermissionDefinitions WHERE Code = N'privacy.manage')
                    INSERT INTO dbo.PermissionDefinitions(Code, Name, Category, Description)
                    VALUES (N'privacy.manage', N'Gestionar privacidad', N'Privacidad', N'Revisar solicitudes de privacidad y configurar politicas de conservacion.');

                INSERT INTO dbo.InstitutionRolePermissions(InstitutionId, InstitutionRoleId, PermissionCode)
                SELECT role.InstitutionId, role.Id, permission.Code
                FROM dbo.InstitutionRoles role
                CROSS JOIN dbo.PermissionDefinitions permission
                WHERE role.IsActive = 1
                  AND role.NormalizedName IN (N'OWNER', N'ADMIN')
                  AND permission.Code = N'privacy.manage'
                  AND NOT EXISTS (
                      SELECT 1 FROM dbo.InstitutionRolePermissions existing
                      WHERE existing.InstitutionId = role.InstitutionId
                        AND existing.InstitutionRoleId = role.Id
                        AND existing.PermissionCode = permission.Code);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                ALTER SECURITY POLICY [Security].[TenantIsolationPolicy]
                    DROP FILTER PREDICATE ON [dbo].[InstitutionDataRetentionPolicies],
                    DROP BLOCK PREDICATE ON [dbo].[InstitutionDataRetentionPolicies] AFTER INSERT,
                    DROP BLOCK PREDICATE ON [dbo].[InstitutionDataRetentionPolicies] AFTER UPDATE,
                    DROP BLOCK PREDICATE ON [dbo].[InstitutionDataRetentionPolicies] BEFORE UPDATE,
                    DROP BLOCK PREDICATE ON [dbo].[InstitutionDataRetentionPolicies] BEFORE DELETE,
                    DROP FILTER PREDICATE ON [dbo].[PrivacyRequests],
                    DROP BLOCK PREDICATE ON [dbo].[PrivacyRequests] AFTER INSERT,
                    DROP BLOCK PREDICATE ON [dbo].[PrivacyRequests] AFTER UPDATE,
                    DROP BLOCK PREDICATE ON [dbo].[PrivacyRequests] BEFORE UPDATE,
                    DROP BLOCK PREDICATE ON [dbo].[PrivacyRequests] BEFORE DELETE;

                REVOKE SELECT, INSERT ON OBJECT::[dbo].[PrivacyRequests] FROM [edunation_app_role];
                REVOKE UPDATE ([Status], [ResolutionNote], [ReviewedByUserId], [ReviewedAt]) ON OBJECT::[dbo].[PrivacyRequests] FROM [edunation_app_role];
                REVOKE SELECT, INSERT, UPDATE ON OBJECT::[dbo].[InstitutionDataRetentionPolicies] FROM [edunation_app_role];
                DELETE FROM dbo.InstitutionRolePermissions WHERE PermissionCode = N'privacy.manage';
                DELETE FROM dbo.PermissionDefinitions WHERE Code = N'privacy.manage';
                """);

            migrationBuilder.DropTable(
                name: "InstitutionDataRetentionPolicies");

            migrationBuilder.DropTable(
                name: "PrivacyRequests");
        }
    }
}
