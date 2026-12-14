using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EduNation.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddInstitutionMessaging : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "InstitutionConversations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InstitutionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Subject = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    LastMessageAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InstitutionConversations", x => x.Id);
                    table.UniqueConstraint("AK_InstitutionConversations_InstitutionId_Id", x => new { x.InstitutionId, x.Id });
                    table.ForeignKey(
                        name: "FK_InstitutionConversations_AspNetUsers_CreatedByUserId",
                        column: x => x.CreatedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InstitutionConversations_Institutions_InstitutionId",
                        column: x => x.InstitutionId,
                        principalTable: "Institutions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "InstitutionConversationParticipants",
                columns: table => new
                {
                    ConversationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    InstitutionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    JoinedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    LastReadAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InstitutionConversationParticipants", x => new { x.ConversationId, x.UserId });
                    table.ForeignKey(
                        name: "FK_InstitutionConversationParticipants_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InstitutionConversationParticipants_InstitutionConversations_InstitutionId_ConversationId",
                        columns: x => new { x.InstitutionId, x.ConversationId },
                        principalTable: "InstitutionConversations",
                        principalColumns: new[] { "InstitutionId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "InstitutionMessages",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ConversationId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InstitutionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SenderUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    Body = table.Column<string>(type: "nvarchar(max)", maxLength: 5000, nullable: false),
                    SentAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InstitutionMessages", x => x.Id);
                    table.ForeignKey(
                        name: "FK_InstitutionMessages_AspNetUsers_SenderUserId",
                        column: x => x.SenderUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InstitutionMessages_InstitutionConversations_InstitutionId_ConversationId",
                        columns: x => new { x.InstitutionId, x.ConversationId },
                        principalTable: "InstitutionConversations",
                        principalColumns: new[] { "InstitutionId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_InstitutionConversationParticipants_InstitutionId_ConversationId",
                table: "InstitutionConversationParticipants",
                columns: new[] { "InstitutionId", "ConversationId" });

            migrationBuilder.CreateIndex(
                name: "IX_InstitutionConversationParticipants_InstitutionId_UserId_ConversationId",
                table: "InstitutionConversationParticipants",
                columns: new[] { "InstitutionId", "UserId", "ConversationId" });

            migrationBuilder.CreateIndex(
                name: "IX_InstitutionConversationParticipants_UserId",
                table: "InstitutionConversationParticipants",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_InstitutionConversations_CreatedByUserId",
                table: "InstitutionConversations",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_InstitutionConversations_InstitutionId_LastMessageAt",
                table: "InstitutionConversations",
                columns: new[] { "InstitutionId", "LastMessageAt" });

            migrationBuilder.CreateIndex(
                name: "IX_InstitutionMessages_InstitutionId_ConversationId_SentAt",
                table: "InstitutionMessages",
                columns: new[] { "InstitutionId", "ConversationId", "SentAt" });

            migrationBuilder.CreateIndex(
                name: "IX_InstitutionMessages_SenderUserId",
                table: "InstitutionMessages",
                column: "SenderUserId");

            migrationBuilder.Sql("""
                INSERT INTO [dbo].[PermissionDefinitions] ([Code], [Name], [Category], [Description])
                VALUES
                    (N'messages.read', N'View internal messages', N'Communication', N'Allows access to conversations in which the user participates.'),
                    (N'messages.send', N'Send internal messages', N'Communication', N'Allows starting conversations and sending messages.');

                ALTER SECURITY POLICY [Security].[TenantIsolationPolicy] WITH (STATE = OFF);

                INSERT INTO [dbo].[InstitutionRolePermissions] ([InstitutionId], [InstitutionRoleId], [PermissionCode])
                SELECT role.[InstitutionId], role.[Id], permission.[Code]
                FROM [dbo].[InstitutionRoles] role
                CROSS JOIN [dbo].[PermissionDefinitions] permission
                WHERE role.[NormalizedName] IN (N'OWNER', N'ADMIN', N'COORDINATOR', N'TEACHER')
                  AND permission.[Code] IN (N'messages.read', N'messages.send')
                  AND NOT EXISTS
                  (
                      SELECT 1 FROM [dbo].[InstitutionRolePermissions] existing
                      WHERE existing.[InstitutionId] = role.[InstitutionId]
                        AND existing.[InstitutionRoleId] = role.[Id]
                        AND existing.[PermissionCode] = permission.[Code]
                  );

                ALTER SECURITY POLICY [Security].[TenantIsolationPolicy]
                    ADD FILTER PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionConversations],
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionConversations] AFTER INSERT,
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionConversations] AFTER UPDATE,
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionConversations] BEFORE UPDATE,
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionConversations] BEFORE DELETE,

                    ADD FILTER PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionConversationParticipants],
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionConversationParticipants] AFTER INSERT,
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionConversationParticipants] AFTER UPDATE,
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionConversationParticipants] BEFORE UPDATE,
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionConversationParticipants] BEFORE DELETE,

                    ADD FILTER PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionMessages],
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionMessages] AFTER INSERT,
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionMessages] AFTER UPDATE,
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionMessages] BEFORE UPDATE,
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionMessages] BEFORE DELETE;
                ALTER SECURITY POLICY [Security].[TenantIsolationPolicy] WITH (STATE = ON);
                """);

        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                ALTER SECURITY POLICY [Security].[TenantIsolationPolicy] WITH (STATE = OFF);
                ALTER SECURITY POLICY [Security].[TenantIsolationPolicy]
                    DROP FILTER PREDICATE ON [dbo].[InstitutionConversations],
                    DROP BLOCK PREDICATE ON [dbo].[InstitutionConversations] AFTER INSERT,
                    DROP BLOCK PREDICATE ON [dbo].[InstitutionConversations] AFTER UPDATE,
                    DROP BLOCK PREDICATE ON [dbo].[InstitutionConversations] BEFORE UPDATE,
                    DROP BLOCK PREDICATE ON [dbo].[InstitutionConversations] BEFORE DELETE,

                    DROP FILTER PREDICATE ON [dbo].[InstitutionConversationParticipants],
                    DROP BLOCK PREDICATE ON [dbo].[InstitutionConversationParticipants] AFTER INSERT,
                    DROP BLOCK PREDICATE ON [dbo].[InstitutionConversationParticipants] AFTER UPDATE,
                    DROP BLOCK PREDICATE ON [dbo].[InstitutionConversationParticipants] BEFORE UPDATE,
                    DROP BLOCK PREDICATE ON [dbo].[InstitutionConversationParticipants] BEFORE DELETE,

                    DROP FILTER PREDICATE ON [dbo].[InstitutionMessages],
                    DROP BLOCK PREDICATE ON [dbo].[InstitutionMessages] AFTER INSERT,
                    DROP BLOCK PREDICATE ON [dbo].[InstitutionMessages] AFTER UPDATE,
                    DROP BLOCK PREDICATE ON [dbo].[InstitutionMessages] BEFORE UPDATE,
                    DROP BLOCK PREDICATE ON [dbo].[InstitutionMessages] BEFORE DELETE;
                ALTER SECURITY POLICY [Security].[TenantIsolationPolicy] WITH (STATE = ON);

                DELETE FROM [dbo].[InstitutionRolePermissions]
                WHERE [PermissionCode] IN (N'messages.read', N'messages.send');
                DELETE FROM [dbo].[PermissionDefinitions]
                WHERE [Code] IN (N'messages.read', N'messages.send');
                """);

            migrationBuilder.DropTable(
                name: "InstitutionConversationParticipants");

            migrationBuilder.DropTable(
                name: "InstitutionMessages");

            migrationBuilder.DropTable(
                name: "InstitutionConversations");
        }
    }
}
