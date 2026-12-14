using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EduNation.Infrastructure.Migrations;

public partial class Stage5SecureDocumentManagement : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "InstitutionDocuments",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                InstitutionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                StudentId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                TeacherId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                Category = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                OriginalFileName = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                ContentType = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                Length = table.Column<long>(type: "bigint", nullable: false),
                Sha256 = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                StorageKey = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                UploadedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                DeletedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                DeletedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_InstitutionDocuments", x => x.Id);
                table.UniqueConstraint("AK_InstitutionDocuments_InstitutionId_Id", x => new { x.InstitutionId, x.Id });
                table.ForeignKey("FK_InstitutionDocuments_Institutions_InstitutionId",
                    x => x.InstitutionId, "Institutions", "Id", onDelete: ReferentialAction.Restrict);
                table.ForeignKey("FK_InstitutionDocuments_Students_InstitutionId_StudentId",
                    x => new { x.InstitutionId, x.StudentId }, "Students", new[] { "InstitutionId", "Id" },
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey("FK_InstitutionDocuments_Teachers_InstitutionId_TeacherId",
                    x => new { x.InstitutionId, x.TeacherId }, "Teachers", new[] { "InstitutionId", "Id" },
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "InstitutionDocumentAccessLogs",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                InstitutionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                DocumentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ActorUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                Action = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                OccurredAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_InstitutionDocumentAccessLogs", x => x.Id);
                table.ForeignKey("FK_InstitutionDocumentAccessLogs_InstitutionDocuments_InstitutionId_DocumentId",
                    x => new { x.InstitutionId, x.DocumentId }, "InstitutionDocuments",
                    new[] { "InstitutionId", "Id" }, onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_InstitutionDocuments_InstitutionId_StudentId_CreatedAt",
            table: "InstitutionDocuments",
            columns: new[] { "InstitutionId", "StudentId", "CreatedAt" });
        migrationBuilder.CreateIndex(
            name: "IX_InstitutionDocuments_InstitutionId_TeacherId_CreatedAt",
            table: "InstitutionDocuments",
            columns: new[] { "InstitutionId", "TeacherId", "CreatedAt" });
        migrationBuilder.CreateIndex(
            name: "IX_InstitutionDocuments_InstitutionId_Category_CreatedAt",
            table: "InstitutionDocuments",
            columns: new[] { "InstitutionId", "Category", "CreatedAt" });
        migrationBuilder.CreateIndex(
            name: "IX_InstitutionDocumentAccessLogs_InstitutionId_DocumentId_OccurredAt",
            table: "InstitutionDocumentAccessLogs",
            columns: new[] { "InstitutionId", "DocumentId", "OccurredAt" });

        migrationBuilder.Sql("""
            EXEC(N'ALTER SECURITY POLICY [Security].[TenantIsolationPolicy]
                ADD FILTER PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionDocuments],
                ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionDocuments] AFTER INSERT,
                ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionDocuments] AFTER UPDATE,
                ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionDocuments] BEFORE UPDATE,
                ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionDocuments] BEFORE DELETE,
                ADD FILTER PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionDocumentAccessLogs],
                ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionDocumentAccessLogs] AFTER INSERT,
                ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionDocumentAccessLogs] AFTER UPDATE,
                ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionDocumentAccessLogs] BEFORE UPDATE,
                ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionDocumentAccessLogs] BEFORE DELETE;');
            EXEC(N'GRANT SELECT, INSERT ON OBJECT::[dbo].[InstitutionDocuments] TO [edunation_app_role];');
            EXEC(N'GRANT UPDATE ([DeletedAt], [DeletedByUserId]) ON OBJECT::[dbo].[InstitutionDocuments] TO [edunation_app_role];');
            EXEC(N'GRANT SELECT, INSERT ON OBJECT::[dbo].[InstitutionDocumentAccessLogs] TO [edunation_app_role];');
            IF NOT EXISTS (SELECT 1 FROM dbo.PermissionDefinitions WHERE Code = N'documents.read')
                INSERT INTO dbo.PermissionDefinitions(Code, Name, Category, Description)
                VALUES (N'documents.read', N'Consultar documentos', N'Documentos', N'Consultar documentos autorizados de la institución.');
            IF NOT EXISTS (SELECT 1 FROM dbo.PermissionDefinitions WHERE Code = N'documents.manage')
                INSERT INTO dbo.PermissionDefinitions(Code, Name, Category, Description)
                VALUES (N'documents.manage', N'Gestionar documentos', N'Documentos', N'Cargar y eliminar lógicamente documentos institucionales.');

            INSERT INTO dbo.InstitutionRolePermissions(InstitutionId, InstitutionRoleId, PermissionCode)
            SELECT role.InstitutionId, role.Id, permission.Code
            FROM dbo.InstitutionRoles role
            CROSS JOIN dbo.PermissionDefinitions permission
            WHERE role.IsActive = 1
              AND role.NormalizedName IN (N'OWNER', N'ADMIN', N'COORDINATOR')
              AND permission.Code IN (N'documents.read', N'documents.manage')
              AND NOT EXISTS (
                  SELECT 1 FROM dbo.InstitutionRolePermissions existing
                  WHERE existing.InstitutionId = role.InstitutionId
                    AND existing.InstitutionRoleId = role.Id
                    AND existing.PermissionCode = permission.Code);
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            ALTER SECURITY POLICY [Security].[TenantIsolationPolicy]
                DROP FILTER PREDICATE ON [dbo].[InstitutionDocumentAccessLogs],
                DROP BLOCK PREDICATE ON [dbo].[InstitutionDocumentAccessLogs] AFTER INSERT,
                DROP BLOCK PREDICATE ON [dbo].[InstitutionDocumentAccessLogs] AFTER UPDATE,
                DROP BLOCK PREDICATE ON [dbo].[InstitutionDocumentAccessLogs] BEFORE UPDATE,
                DROP BLOCK PREDICATE ON [dbo].[InstitutionDocumentAccessLogs] BEFORE DELETE,
                DROP FILTER PREDICATE ON [dbo].[InstitutionDocuments],
                DROP BLOCK PREDICATE ON [dbo].[InstitutionDocuments] AFTER INSERT,
                DROP BLOCK PREDICATE ON [dbo].[InstitutionDocuments] AFTER UPDATE,
                DROP BLOCK PREDICATE ON [dbo].[InstitutionDocuments] BEFORE UPDATE,
                DROP BLOCK PREDICATE ON [dbo].[InstitutionDocuments] BEFORE DELETE;

            REVOKE SELECT, INSERT ON OBJECT::[dbo].[InstitutionDocuments] FROM [edunation_app_role];
            REVOKE UPDATE ([DeletedAt], [DeletedByUserId]) ON OBJECT::[dbo].[InstitutionDocuments] FROM [edunation_app_role];
            REVOKE SELECT, INSERT ON OBJECT::[dbo].[InstitutionDocumentAccessLogs] FROM [edunation_app_role];
            DELETE FROM dbo.InstitutionRolePermissions WHERE PermissionCode IN (N'documents.read', N'documents.manage');
            DELETE FROM dbo.PermissionDefinitions WHERE Code IN (N'documents.read', N'documents.manage');
            """);

        migrationBuilder.DropTable(name: "InstitutionDocumentAccessLogs");
        migrationBuilder.DropTable(name: "InstitutionDocuments");
    }
}