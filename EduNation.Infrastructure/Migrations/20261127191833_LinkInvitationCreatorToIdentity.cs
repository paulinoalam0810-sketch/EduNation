using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EduNation.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class LinkInvitationCreatorToIdentity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_InstitutionInvitations_InvitedByUserId",
                table: "InstitutionInvitations",
                column: "InvitedByUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_InstitutionInvitations_AspNetUsers_InvitedByUserId",
                table: "InstitutionInvitations",
                column: "InvitedByUserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_InstitutionInvitations_AspNetUsers_InvitedByUserId",
                table: "InstitutionInvitations");

            migrationBuilder.DropIndex(
                name: "IX_InstitutionInvitations_InvitedByUserId",
                table: "InstitutionInvitations");
        }
    }
}
