using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EduNation.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddInstitutionNotifications : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "InstitutionNotifications",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InstitutionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RecipientUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    Type = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    Message = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    ActionUrl = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: true),
                    DeduplicationKey = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ReadAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InstitutionNotifications", x => x.Id);
                    table.ForeignKey(
                        name: "FK_InstitutionNotifications_AspNetUsers_RecipientUserId",
                        column: x => x.RecipientUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InstitutionNotifications_Institutions_InstitutionId",
                        column: x => x.InstitutionId,
                        principalTable: "Institutions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_InstitutionNotifications_Recipient_CreatedAt",
                table: "InstitutionNotifications",
                columns: new[] { "InstitutionId", "RecipientUserId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_InstitutionNotifications_RecipientUserId",
                table: "InstitutionNotifications",
                column: "RecipientUserId");

            migrationBuilder.CreateIndex(
                name: "UX_InstitutionNotifications_Recipient_Deduplication",
                table: "InstitutionNotifications",
                columns: new[] { "InstitutionId", "RecipientUserId", "DeduplicationKey" },
                unique: true);

            migrationBuilder.Sql("""
                EXEC(N'
                ALTER SECURITY POLICY [Security].[TenantIsolationPolicy]
                    ADD FILTER PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionNotifications],
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionNotifications] AFTER INSERT,
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionNotifications] AFTER UPDATE,
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionNotifications] BEFORE UPDATE,
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionNotifications] BEFORE DELETE;
                ');

                GRANT SELECT, INSERT ON OBJECT::[dbo].[InstitutionNotifications] TO [edunation_app_role];
                GRANT UPDATE ([ReadAt]) ON OBJECT::[dbo].[InstitutionNotifications] TO [edunation_app_role];
                REVOKE DELETE ON OBJECT::[dbo].[InstitutionNotifications] FROM [edunation_app_role];
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                EXEC(N'
                ALTER SECURITY POLICY [Security].[TenantIsolationPolicy]
                    DROP FILTER PREDICATE ON [dbo].[InstitutionNotifications],
                    DROP BLOCK PREDICATE ON [dbo].[InstitutionNotifications] AFTER INSERT,
                    DROP BLOCK PREDICATE ON [dbo].[InstitutionNotifications] AFTER UPDATE,
                    DROP BLOCK PREDICATE ON [dbo].[InstitutionNotifications] BEFORE UPDATE,
                    DROP BLOCK PREDICATE ON [dbo].[InstitutionNotifications] BEFORE DELETE;
                ');

                REVOKE SELECT, INSERT ON OBJECT::[dbo].[InstitutionNotifications] FROM [edunation_app_role];
                REVOKE UPDATE ([ReadAt]) ON OBJECT::[dbo].[InstitutionNotifications] FROM [edunation_app_role];
                """);

            migrationBuilder.DropTable(
                name: "InstitutionNotifications");
        }
    }
}
