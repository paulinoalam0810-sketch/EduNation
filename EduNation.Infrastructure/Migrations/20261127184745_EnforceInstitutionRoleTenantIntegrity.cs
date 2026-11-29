using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EduNation.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class EnforceInstitutionRoleTenantIntegrity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_InstitutionInvitations_InstitutionRoles_InstitutionRoleId",
                table: "InstitutionInvitations");

            migrationBuilder.DropForeignKey(
                name: "FK_UserInstitutionRoles_InstitutionRoles_InstitutionRoleId",
                table: "UserInstitutionRoles");

            migrationBuilder.DropIndex(
                name: "IX_UserInstitutionRoles_InstitutionId",
                table: "UserInstitutionRoles");

            migrationBuilder.DropIndex(
                name: "IX_UserInstitutionRoles_InstitutionRoleId",
                table: "UserInstitutionRoles");

            migrationBuilder.DropIndex(
                name: "IX_InstitutionInvitations_InstitutionRoleId",
                table: "InstitutionInvitations");

            migrationBuilder.AddUniqueConstraint(
                name: "AK_InstitutionRoles_InstitutionId_Id",
                table: "InstitutionRoles",
                columns: new[] { "InstitutionId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_UserInstitutionRoles_InstitutionId_InstitutionRoleId",
                table: "UserInstitutionRoles",
                columns: new[] { "InstitutionId", "InstitutionRoleId" });

            migrationBuilder.CreateIndex(
                name: "IX_InstitutionInvitations_InstitutionId_InstitutionRoleId",
                table: "InstitutionInvitations",
                columns: new[] { "InstitutionId", "InstitutionRoleId" });

            migrationBuilder.AddForeignKey(
                name: "FK_InstitutionInvitations_InstitutionRoles_InstitutionId_InstitutionRoleId",
                table: "InstitutionInvitations",
                columns: new[] { "InstitutionId", "InstitutionRoleId" },
                principalTable: "InstitutionRoles",
                principalColumns: new[] { "InstitutionId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_UserInstitutionRoles_InstitutionRoles_InstitutionId_InstitutionRoleId",
                table: "UserInstitutionRoles",
                columns: new[] { "InstitutionId", "InstitutionRoleId" },
                principalTable: "InstitutionRoles",
                principalColumns: new[] { "InstitutionId", "Id" },
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_InstitutionInvitations_InstitutionRoles_InstitutionId_InstitutionRoleId",
                table: "InstitutionInvitations");

            migrationBuilder.DropForeignKey(
                name: "FK_UserInstitutionRoles_InstitutionRoles_InstitutionId_InstitutionRoleId",
                table: "UserInstitutionRoles");

            migrationBuilder.DropIndex(
                name: "IX_UserInstitutionRoles_InstitutionId_InstitutionRoleId",
                table: "UserInstitutionRoles");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_InstitutionRoles_InstitutionId_Id",
                table: "InstitutionRoles");

            migrationBuilder.DropIndex(
                name: "IX_InstitutionInvitations_InstitutionId_InstitutionRoleId",
                table: "InstitutionInvitations");

            migrationBuilder.CreateIndex(
                name: "IX_UserInstitutionRoles_InstitutionId",
                table: "UserInstitutionRoles",
                column: "InstitutionId");

            migrationBuilder.CreateIndex(
                name: "IX_UserInstitutionRoles_InstitutionRoleId",
                table: "UserInstitutionRoles",
                column: "InstitutionRoleId");

            migrationBuilder.CreateIndex(
                name: "IX_InstitutionInvitations_InstitutionRoleId",
                table: "InstitutionInvitations",
                column: "InstitutionRoleId");

            migrationBuilder.AddForeignKey(
                name: "FK_InstitutionInvitations_InstitutionRoles_InstitutionRoleId",
                table: "InstitutionInvitations",
                column: "InstitutionRoleId",
                principalTable: "InstitutionRoles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_UserInstitutionRoles_InstitutionRoles_InstitutionRoleId",
                table: "UserInstitutionRoles",
                column: "InstitutionRoleId",
                principalTable: "InstitutionRoles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
