using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EduNation.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Stage4CampusAndEvaluationPublication : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "CampusId",
                table: "Students",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsPublished",
                table: "Evaluations",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "PublishedAt",
                table: "Evaluations",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Students_InstitutionId_CampusId",
                table: "Students",
                columns: new[] { "InstitutionId", "CampusId" });

            migrationBuilder.AddForeignKey(
                name: "FK_Students_Campuses_InstitutionId_CampusId",
                table: "Students",
                columns: new[] { "InstitutionId", "CampusId" },
                principalTable: "Campuses",
                principalColumns: new[] { "InstitutionId", "Id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Students_Campuses_InstitutionId_CampusId",
                table: "Students");

            migrationBuilder.DropIndex(
                name: "IX_Students_InstitutionId_CampusId",
                table: "Students");

            migrationBuilder.DropColumn(
                name: "CampusId",
                table: "Students");

            migrationBuilder.DropColumn(
                name: "IsPublished",
                table: "Evaluations");

            migrationBuilder.DropColumn(
                name: "PublishedAt",
                table: "Evaluations");
        }
    }
}
