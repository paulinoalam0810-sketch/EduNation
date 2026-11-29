using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EduNation.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Stage4AttendanceMultipleSessions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Attendances_InstitutionId_EnrollmentId_Date",
                table: "Attendances");

            migrationBuilder.CreateIndex(
                name: "IX_Attendances_InstitutionId_EnrollmentId_AttendanceSessionId",
                table: "Attendances",
                columns: new[] { "InstitutionId", "EnrollmentId", "AttendanceSessionId" },
                unique: true,
                filter: "[AttendanceSessionId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Attendances_InstitutionId_EnrollmentId_AttendanceSessionId",
                table: "Attendances");

            migrationBuilder.CreateIndex(
                name: "IX_Attendances_InstitutionId_EnrollmentId_Date",
                table: "Attendances",
                columns: new[] { "InstitutionId", "EnrollmentId", "Date" },
                unique: true);
        }
    }
}
