using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EduNation.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCourseSchedules : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CourseSchedules",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InstitutionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseSectionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DayOfWeek = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    StartTime = table.Column<TimeOnly>(type: "time", nullable: false),
                    EndTime = table.Column<TimeOnly>(type: "time", nullable: false),
                    CampusId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Location = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    DeliveryMode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CourseSchedules", x => x.Id);
                    table.UniqueConstraint("AK_CourseSchedules_InstitutionId_Id", x => new { x.InstitutionId, x.Id });
                    table.CheckConstraint("CK_CourseSchedules_TimeRange", "[StartTime] < [EndTime]");
                    table.ForeignKey(
                        name: "FK_CourseSchedules_Campuses_InstitutionId_CampusId",
                        columns: x => new { x.InstitutionId, x.CampusId },
                        principalTable: "Campuses",
                        principalColumns: new[] { "InstitutionId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CourseSchedules_CourseSections_InstitutionId_CourseSectionId",
                        columns: x => new { x.InstitutionId, x.CourseSectionId },
                        principalTable: "CourseSections",
                        principalColumns: new[] { "InstitutionId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CourseSchedules_Institutions_InstitutionId",
                        column: x => x.InstitutionId,
                        principalTable: "Institutions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CourseSchedules_InstitutionId_CampusId_DayOfWeek_Location_StartTime",
                table: "CourseSchedules",
                columns: new[] { "InstitutionId", "CampusId", "DayOfWeek", "Location", "StartTime" });

            migrationBuilder.CreateIndex(
                name: "IX_CourseSchedules_InstitutionId_CourseSectionId_DayOfWeek_StartTime",
                table: "CourseSchedules",
                columns: new[] { "InstitutionId", "CourseSectionId", "DayOfWeek", "StartTime" });

            migrationBuilder.Sql("""
                EXEC(N'
                ALTER SECURITY POLICY [Security].[TenantIsolationPolicy]
                    ADD FILTER PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[CourseSchedules],
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[CourseSchedules] AFTER INSERT,
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[CourseSchedules] AFTER UPDATE,
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[CourseSchedules] BEFORE UPDATE,
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[CourseSchedules] BEFORE DELETE;
                ');

                GRANT SELECT, INSERT, UPDATE ON OBJECT::[dbo].[CourseSchedules] TO [edunation_app_role];
                REVOKE DELETE ON OBJECT::[dbo].[CourseSchedules] FROM [edunation_app_role];
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                ALTER SECURITY POLICY [Security].[TenantIsolationPolicy]
                    DROP FILTER PREDICATE ON [dbo].[CourseSchedules],
                    DROP BLOCK PREDICATE ON [dbo].[CourseSchedules] AFTER INSERT,
                    DROP BLOCK PREDICATE ON [dbo].[CourseSchedules] AFTER UPDATE,
                    DROP BLOCK PREDICATE ON [dbo].[CourseSchedules] BEFORE UPDATE,
                    DROP BLOCK PREDICATE ON [dbo].[CourseSchedules] BEFORE DELETE;

                REVOKE SELECT, INSERT, UPDATE ON OBJECT::[dbo].[CourseSchedules] FROM [edunation_app_role];
                """);

            migrationBuilder.DropTable(
                name: "CourseSchedules");
        }
    }
}
