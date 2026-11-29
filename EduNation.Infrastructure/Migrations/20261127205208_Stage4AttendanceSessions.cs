using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EduNation.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Stage4AttendanceSessions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "AttendanceSessionId",
                table: "Attendances",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Attendances_InstitutionId_AttendanceSessionId",
                table: "Attendances",
                columns: new[] { "InstitutionId", "AttendanceSessionId" });

            migrationBuilder.AddForeignKey(
                name: "FK_Attendances_AttendanceSessions_InstitutionId_AttendanceSessionId",
                table: "Attendances",
                columns: new[] { "InstitutionId", "AttendanceSessionId" },
                principalTable: "AttendanceSessions",
                principalColumns: new[] { "InstitutionId", "Id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Attendances_AttendanceSessions_InstitutionId_AttendanceSessionId",
                table: "Attendances");

            migrationBuilder.DropIndex(
                name: "IX_Attendances_InstitutionId_AttendanceSessionId",
                table: "Attendances");

            migrationBuilder.DropColumn(
                name: "AttendanceSessionId",
                table: "Attendances");
        }
    }
}
