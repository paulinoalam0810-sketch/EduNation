using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EduNation.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Stage3IdentityIntegrityHardening : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_UserInstitutionRoles_AspNetUsers_UserId",
                table: "UserInstitutionRoles");

            migrationBuilder.AddForeignKey(
                name: "FK_UserInstitutionRoles_UserInstitutions_UserId_InstitutionId",
                table: "UserInstitutionRoles",
                columns: new[] { "UserId", "InstitutionId" },
                principalTable: "UserInstitutions",
                principalColumns: new[] { "UserId", "InstitutionId" },
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_UserInstitutions_AspNetUsers_UserId",
                table: "UserInstitutions",
                column: "UserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_UserInstitutionRoles_UserInstitutions_UserId_InstitutionId",
                table: "UserInstitutionRoles");

            migrationBuilder.DropForeignKey(
                name: "FK_UserInstitutions_AspNetUsers_UserId",
                table: "UserInstitutions");

            migrationBuilder.AddForeignKey(
                name: "FK_UserInstitutionRoles_AspNetUsers_UserId",
                table: "UserInstitutionRoles",
                column: "UserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
