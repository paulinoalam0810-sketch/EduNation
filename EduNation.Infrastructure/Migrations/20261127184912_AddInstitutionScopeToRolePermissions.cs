using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EduNation.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddInstitutionScopeToRolePermissions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_InstitutionRolePermissions_InstitutionRoles_InstitutionRoleId",
                table: "InstitutionRolePermissions");

            migrationBuilder.DropPrimaryKey(
                name: "PK_InstitutionRolePermissions",
                table: "InstitutionRolePermissions");

            migrationBuilder.AddColumn<Guid>(
                name: "InstitutionId",
                table: "InstitutionRolePermissions",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddPrimaryKey(
                name: "PK_InstitutionRolePermissions",
                table: "InstitutionRolePermissions",
                columns: new[] { "InstitutionId", "InstitutionRoleId", "PermissionCode" });

            migrationBuilder.AddForeignKey(
                name: "FK_InstitutionRolePermissions_InstitutionRoles_InstitutionId_InstitutionRoleId",
                table: "InstitutionRolePermissions",
                columns: new[] { "InstitutionId", "InstitutionRoleId" },
                principalTable: "InstitutionRoles",
                principalColumns: new[] { "InstitutionId", "Id" },
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_InstitutionRolePermissions_InstitutionRoles_InstitutionId_InstitutionRoleId",
                table: "InstitutionRolePermissions");

            migrationBuilder.DropPrimaryKey(
                name: "PK_InstitutionRolePermissions",
                table: "InstitutionRolePermissions");

            migrationBuilder.DropColumn(
                name: "InstitutionId",
                table: "InstitutionRolePermissions");

            migrationBuilder.AddPrimaryKey(
                name: "PK_InstitutionRolePermissions",
                table: "InstitutionRolePermissions",
                columns: new[] { "InstitutionRoleId", "PermissionCode" });

            migrationBuilder.AddForeignKey(
                name: "FK_InstitutionRolePermissions_InstitutionRoles_InstitutionRoleId",
                table: "InstitutionRolePermissions",
                column: "InstitutionRoleId",
                principalTable: "InstitutionRoles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
