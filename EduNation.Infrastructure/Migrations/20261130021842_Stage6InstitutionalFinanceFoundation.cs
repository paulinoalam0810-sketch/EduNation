using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EduNation.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Stage6InstitutionalFinanceFoundation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "FeeConcepts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InstitutionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    CurrencyCode = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Category = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    DefaultAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FeeConcepts", x => x.Id);
                    table.UniqueConstraint("AK_FeeConcepts_InstitutionId_Id", x => new { x.InstitutionId, x.Id });
                    table.ForeignKey(
                        name: "FK_FeeConcepts_Institutions_InstitutionId",
                        column: x => x.InstitutionId,
                        principalTable: "Institutions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "InstitutionFinanceSettings",
                columns: table => new
                {
                    InstitutionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CurrencyCode = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InstitutionFinanceSettings", x => x.InstitutionId);
                    table.ForeignKey(
                        name: "FK_InstitutionFinanceSettings_Institutions_InstitutionId",
                        column: x => x.InstitutionId,
                        principalTable: "Institutions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StudentPayments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InstitutionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ReceiptNumber = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    PaymentDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CurrencyCode = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    Method = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Reference = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentPayments", x => x.Id);
                    table.UniqueConstraint("AK_StudentPayments_InstitutionId_Id", x => new { x.InstitutionId, x.Id });
                    table.ForeignKey(
                        name: "FK_StudentPayments_Institutions_InstitutionId",
                        column: x => x.InstitutionId,
                        principalTable: "Institutions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentPayments_Students_InstitutionId_StudentId",
                        columns: x => new { x.InstitutionId, x.StudentId },
                        principalTable: "Students",
                        principalColumns: new[] { "InstitutionId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StudentCharges",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InstitutionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FeeConceptId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AcademicPeriodId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Description = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    CurrencyCode = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    AdjustedAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    PaidAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    DueDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentCharges", x => x.Id);
                    table.UniqueConstraint("AK_StudentCharges_InstitutionId_Id", x => new { x.InstitutionId, x.Id });
                    table.ForeignKey(
                        name: "FK_StudentCharges_AcademicPeriods_InstitutionId_AcademicPeriodId",
                        columns: x => new { x.InstitutionId, x.AcademicPeriodId },
                        principalTable: "AcademicPeriods",
                        principalColumns: new[] { "InstitutionId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentCharges_FeeConcepts_InstitutionId_FeeConceptId",
                        columns: x => new { x.InstitutionId, x.FeeConceptId },
                        principalTable: "FeeConcepts",
                        principalColumns: new[] { "InstitutionId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentCharges_Institutions_InstitutionId",
                        column: x => x.InstitutionId,
                        principalTable: "Institutions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentCharges_Students_InstitutionId_StudentId",
                        columns: x => new { x.InstitutionId, x.StudentId },
                        principalTable: "Students",
                        principalColumns: new[] { "InstitutionId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PaymentAllocations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InstitutionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentPaymentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentChargeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PaymentAllocations", x => x.Id);
                    table.UniqueConstraint("AK_PaymentAllocations_InstitutionId_Id", x => new { x.InstitutionId, x.Id });
                    table.ForeignKey(
                        name: "FK_PaymentAllocations_Institutions_InstitutionId",
                        column: x => x.InstitutionId,
                        principalTable: "Institutions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PaymentAllocations_StudentCharges_InstitutionId_StudentChargeId",
                        columns: x => new { x.InstitutionId, x.StudentChargeId },
                        principalTable: "StudentCharges",
                        principalColumns: new[] { "InstitutionId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PaymentAllocations_StudentPayments_InstitutionId_StudentPaymentId",
                        columns: x => new { x.InstitutionId, x.StudentPaymentId },
                        principalTable: "StudentPayments",
                        principalColumns: new[] { "InstitutionId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StudentChargeAdjustments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InstitutionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentChargeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Type = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    ApprovedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentChargeAdjustments", x => x.Id);
                    table.UniqueConstraint("AK_StudentChargeAdjustments_InstitutionId_Id", x => new { x.InstitutionId, x.Id });
                    table.ForeignKey(
                        name: "FK_StudentChargeAdjustments_Institutions_InstitutionId",
                        column: x => x.InstitutionId,
                        principalTable: "Institutions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentChargeAdjustments_StudentCharges_InstitutionId_StudentChargeId",
                        columns: x => new { x.InstitutionId, x.StudentChargeId },
                        principalTable: "StudentCharges",
                        principalColumns: new[] { "InstitutionId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FeeConcepts_InstitutionId_Code",
                table: "FeeConcepts",
                columns: new[] { "InstitutionId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PaymentAllocations_InstitutionId_StudentChargeId",
                table: "PaymentAllocations",
                columns: new[] { "InstitutionId", "StudentChargeId" });

            migrationBuilder.CreateIndex(
                name: "IX_PaymentAllocations_InstitutionId_StudentPaymentId_StudentChargeId",
                table: "PaymentAllocations",
                columns: new[] { "InstitutionId", "StudentPaymentId", "StudentChargeId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StudentChargeAdjustments_InstitutionId_StudentChargeId",
                table: "StudentChargeAdjustments",
                columns: new[] { "InstitutionId", "StudentChargeId" });

            migrationBuilder.CreateIndex(
                name: "IX_StudentCharges_InstitutionId_AcademicPeriodId",
                table: "StudentCharges",
                columns: new[] { "InstitutionId", "AcademicPeriodId" });

            migrationBuilder.CreateIndex(
                name: "IX_StudentCharges_InstitutionId_FeeConceptId",
                table: "StudentCharges",
                columns: new[] { "InstitutionId", "FeeConceptId" });

            migrationBuilder.CreateIndex(
                name: "IX_StudentCharges_InstitutionId_StudentId_DueDate",
                table: "StudentCharges",
                columns: new[] { "InstitutionId", "StudentId", "DueDate" });

            migrationBuilder.CreateIndex(
                name: "IX_StudentPayments_InstitutionId_ReceiptNumber",
                table: "StudentPayments",
                columns: new[] { "InstitutionId", "ReceiptNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StudentPayments_InstitutionId_StudentId_PaymentDate",
                table: "StudentPayments",
                columns: new[] { "InstitutionId", "StudentId", "PaymentDate" });

            migrationBuilder.Sql("""
                EXEC(N'
                ALTER SECURITY POLICY [Security].[TenantIsolationPolicy]
                    ADD FILTER PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[FeeConcepts],
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[FeeConcepts] AFTER INSERT,
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[FeeConcepts] AFTER UPDATE,
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[FeeConcepts] BEFORE UPDATE,
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[FeeConcepts] BEFORE DELETE,
                    ADD FILTER PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionFinanceSettings],
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionFinanceSettings] AFTER INSERT,
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionFinanceSettings] AFTER UPDATE,
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionFinanceSettings] BEFORE UPDATE,
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionFinanceSettings] BEFORE DELETE,
                    ADD FILTER PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[StudentCharges],
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[StudentCharges] AFTER INSERT,
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[StudentCharges] AFTER UPDATE,
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[StudentCharges] BEFORE UPDATE,
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[StudentCharges] BEFORE DELETE,
                    ADD FILTER PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[StudentChargeAdjustments],
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[StudentChargeAdjustments] AFTER INSERT,
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[StudentChargeAdjustments] AFTER UPDATE,
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[StudentChargeAdjustments] BEFORE UPDATE,
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[StudentChargeAdjustments] BEFORE DELETE,
                    ADD FILTER PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[StudentPayments],
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[StudentPayments] AFTER INSERT,
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[StudentPayments] AFTER UPDATE,
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[StudentPayments] BEFORE UPDATE,
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[StudentPayments] BEFORE DELETE,
                    ADD FILTER PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[PaymentAllocations],
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[PaymentAllocations] AFTER INSERT,
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[PaymentAllocations] AFTER UPDATE,
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[PaymentAllocations] BEFORE UPDATE,
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[PaymentAllocations] BEFORE DELETE;
                ');

                GRANT SELECT, INSERT, UPDATE ON OBJECT::[dbo].[FeeConcepts] TO [edunation_app_role];
                GRANT SELECT, INSERT, UPDATE ON OBJECT::[dbo].[InstitutionFinanceSettings] TO [edunation_app_role];
                GRANT SELECT, INSERT, UPDATE ON OBJECT::[dbo].[StudentCharges] TO [edunation_app_role];
                GRANT SELECT, INSERT ON OBJECT::[dbo].[StudentChargeAdjustments] TO [edunation_app_role];
                GRANT SELECT, INSERT ON OBJECT::[dbo].[StudentPayments] TO [edunation_app_role];
                GRANT SELECT, INSERT ON OBJECT::[dbo].[PaymentAllocations] TO [edunation_app_role];

                IF NOT EXISTS (SELECT 1 FROM dbo.PermissionDefinitions WHERE Code = N'finance.read')
                    INSERT INTO dbo.PermissionDefinitions(Code, Name, Category, Description)
                    VALUES (N'finance.read', N'Consultar finanzas', N'Finanzas', N'Consultar cargos, pagos, recibos y estados de cuenta.');
                IF NOT EXISTS (SELECT 1 FROM dbo.PermissionDefinitions WHERE Code = N'finance.charges.manage')
                    INSERT INTO dbo.PermissionDefinitions(Code, Name, Category, Description)
                    VALUES (N'finance.charges.manage', N'Gestionar cargos', N'Finanzas', N'Crear conceptos de cobro y cargos estudiantiles.');
                IF NOT EXISTS (SELECT 1 FROM dbo.PermissionDefinitions WHERE Code = N'finance.payments.record')
                    INSERT INTO dbo.PermissionDefinitions(Code, Name, Category, Description)
                    VALUES (N'finance.payments.record', N'Registrar pagos', N'Finanzas', N'Registrar pagos presenciales y emitir recibos.');
                IF NOT EXISTS (SELECT 1 FROM dbo.PermissionDefinitions WHERE Code = N'finance.adjustments.approve')
                    INSERT INTO dbo.PermissionDefinitions(Code, Name, Category, Description)
                    VALUES (N'finance.adjustments.approve', N'Aprobar ajustes financieros', N'Finanzas', N'Autorizar descuentos, becas y exoneraciones.');
                IF NOT EXISTS (SELECT 1 FROM dbo.PermissionDefinitions WHERE Code = N'finance.settings.manage')
                    INSERT INTO dbo.PermissionDefinitions(Code, Name, Category, Description)
                    VALUES (N'finance.settings.manage', N'Configurar finanzas', N'Finanzas', N'Configurar la moneda principal y parámetros financieros de la institución.');

                INSERT INTO dbo.InstitutionRolePermissions(InstitutionId, InstitutionRoleId, PermissionCode)
                SELECT role.InstitutionId, role.Id, permission.Code
                FROM dbo.InstitutionRoles role
                INNER JOIN dbo.PermissionDefinitions permission
                    ON permission.Code IN (N'finance.read', N'finance.charges.manage', N'finance.payments.record', N'finance.adjustments.approve', N'finance.settings.manage')
                WHERE role.IsActive = 1
                  AND role.NormalizedName IN (N'OWNER', N'ADMIN')
                  AND NOT EXISTS (
                    SELECT 1 FROM dbo.InstitutionRolePermissions existing
                    WHERE existing.InstitutionId = role.InstitutionId
                      AND existing.InstitutionRoleId = role.Id
                      AND existing.PermissionCode = permission.Code);
                INSERT INTO dbo.InstitutionRolePermissions(InstitutionId, InstitutionRoleId, PermissionCode)
                SELECT role.InstitutionId, role.Id, permission.Code
                FROM dbo.InstitutionRoles role
                INNER JOIN dbo.PermissionDefinitions permission
                    ON permission.Code IN (N'finance.read', N'finance.charges.manage', N'finance.payments.record')
                WHERE role.IsActive = 1
                  AND role.NormalizedName = N'COORDINATOR'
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
                    DROP FILTER PREDICATE ON [dbo].[FeeConcepts],
                    DROP BLOCK PREDICATE ON [dbo].[FeeConcepts] AFTER INSERT,
                    DROP BLOCK PREDICATE ON [dbo].[FeeConcepts] AFTER UPDATE,
                    DROP BLOCK PREDICATE ON [dbo].[FeeConcepts] BEFORE UPDATE,
                    DROP BLOCK PREDICATE ON [dbo].[FeeConcepts] BEFORE DELETE,
                    DROP FILTER PREDICATE ON [dbo].[InstitutionFinanceSettings],
                    DROP BLOCK PREDICATE ON [dbo].[InstitutionFinanceSettings] AFTER INSERT,
                    DROP BLOCK PREDICATE ON [dbo].[InstitutionFinanceSettings] AFTER UPDATE,
                    DROP BLOCK PREDICATE ON [dbo].[InstitutionFinanceSettings] BEFORE UPDATE,
                    DROP BLOCK PREDICATE ON [dbo].[InstitutionFinanceSettings] BEFORE DELETE,
                    DROP FILTER PREDICATE ON [dbo].[StudentCharges],
                    DROP BLOCK PREDICATE ON [dbo].[StudentCharges] AFTER INSERT,
                    DROP BLOCK PREDICATE ON [dbo].[StudentCharges] AFTER UPDATE,
                    DROP BLOCK PREDICATE ON [dbo].[StudentCharges] BEFORE UPDATE,
                    DROP BLOCK PREDICATE ON [dbo].[StudentCharges] BEFORE DELETE,
                    DROP FILTER PREDICATE ON [dbo].[StudentChargeAdjustments],
                    DROP BLOCK PREDICATE ON [dbo].[StudentChargeAdjustments] AFTER INSERT,
                    DROP BLOCK PREDICATE ON [dbo].[StudentChargeAdjustments] AFTER UPDATE,
                    DROP BLOCK PREDICATE ON [dbo].[StudentChargeAdjustments] BEFORE UPDATE,
                    DROP BLOCK PREDICATE ON [dbo].[StudentChargeAdjustments] BEFORE DELETE,
                    DROP FILTER PREDICATE ON [dbo].[StudentPayments],
                    DROP BLOCK PREDICATE ON [dbo].[StudentPayments] AFTER INSERT,
                    DROP BLOCK PREDICATE ON [dbo].[StudentPayments] AFTER UPDATE,
                    DROP BLOCK PREDICATE ON [dbo].[StudentPayments] BEFORE UPDATE,
                    DROP BLOCK PREDICATE ON [dbo].[StudentPayments] BEFORE DELETE,
                    DROP FILTER PREDICATE ON [dbo].[PaymentAllocations],
                    DROP BLOCK PREDICATE ON [dbo].[PaymentAllocations] AFTER INSERT,
                    DROP BLOCK PREDICATE ON [dbo].[PaymentAllocations] AFTER UPDATE,
                    DROP BLOCK PREDICATE ON [dbo].[PaymentAllocations] BEFORE UPDATE,
                    DROP BLOCK PREDICATE ON [dbo].[PaymentAllocations] BEFORE DELETE;

                REVOKE SELECT, INSERT, UPDATE ON OBJECT::[dbo].[FeeConcepts] FROM [edunation_app_role];
                REVOKE SELECT, INSERT, UPDATE ON OBJECT::[dbo].[InstitutionFinanceSettings] FROM [edunation_app_role];
                REVOKE SELECT, INSERT, UPDATE ON OBJECT::[dbo].[StudentCharges] FROM [edunation_app_role];
                REVOKE SELECT, INSERT ON OBJECT::[dbo].[StudentChargeAdjustments] FROM [edunation_app_role];
                REVOKE SELECT, INSERT ON OBJECT::[dbo].[StudentPayments] FROM [edunation_app_role];
                REVOKE SELECT, INSERT ON OBJECT::[dbo].[PaymentAllocations] FROM [edunation_app_role];

                DELETE FROM dbo.InstitutionRolePermissions
                WHERE PermissionCode IN (N'finance.read', N'finance.charges.manage', N'finance.payments.record', N'finance.adjustments.approve', N'finance.settings.manage');
                DELETE FROM dbo.PermissionDefinitions
                WHERE Code IN (N'finance.read', N'finance.charges.manage', N'finance.payments.record', N'finance.adjustments.approve', N'finance.settings.manage');
                """);

            migrationBuilder.DropTable(
                name: "InstitutionFinanceSettings");

            migrationBuilder.DropTable(
                name: "PaymentAllocations");

            migrationBuilder.DropTable(
                name: "StudentChargeAdjustments");

            migrationBuilder.DropTable(
                name: "StudentPayments");

            migrationBuilder.DropTable(
                name: "StudentCharges");

            migrationBuilder.DropTable(
                name: "FeeConcepts");
        }
    }
}
