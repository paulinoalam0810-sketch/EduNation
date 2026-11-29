using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EduNation.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class PreserveLegacyAttendanceUniqueness : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_Attendances_InstitutionId_EnrollmentId_Date",
                table: "Attendances",
                columns: new[] { "InstitutionId", "EnrollmentId", "Date" },
                unique: true,
                filter: "[AttendanceSessionId] IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Attendances_InstitutionId_EnrollmentId_Date",
                table: "Attendances");
        }
    }
}
