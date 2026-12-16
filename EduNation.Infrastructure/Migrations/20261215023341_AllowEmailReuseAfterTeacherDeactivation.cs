using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EduNation.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AllowEmailReuseAfterTeacherDeactivation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Teachers_InstitutionId_Email",
                table: "Teachers");

            migrationBuilder.CreateIndex(
                name: "IX_Teachers_InstitutionId_Email",
                table: "Teachers",
                columns: new[] { "InstitutionId", "Email" },
                unique: true,
                filter: "[IsActive] = 1");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Teachers_InstitutionId_Email",
                table: "Teachers");

            migrationBuilder.CreateIndex(
                name: "IX_Teachers_InstitutionId_Email",
                table: "Teachers",
                columns: new[] { "InstitutionId", "Email" },
                unique: true);
        }
    }
}
