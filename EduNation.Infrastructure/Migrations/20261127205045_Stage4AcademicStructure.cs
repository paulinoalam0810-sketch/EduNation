using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace EduNation.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Stage4AcademicStructure : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "InstitutionSubjectId",
                table: "CourseSections",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "AttendanceSessions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InstitutionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseSectionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SessionDate = table.Column<DateOnly>(type: "date", nullable: false),
                    StartTime = table.Column<TimeOnly>(type: "time", nullable: false),
                    Topic = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AttendanceSessions", x => x.Id);
                    table.UniqueConstraint("AK_AttendanceSessions_InstitutionId_Id", x => new { x.InstitutionId, x.Id });
                    table.ForeignKey(
                        name: "FK_AttendanceSessions_CourseSections_InstitutionId_CourseSectionId",
                        columns: x => new { x.InstitutionId, x.CourseSectionId },
                        principalTable: "CourseSections",
                        principalColumns: new[] { "InstitutionId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AttendanceSessions_Institutions_InstitutionId",
                        column: x => x.InstitutionId,
                        principalTable: "Institutions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Campuses",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InstitutionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Address = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IsMain = table.Column<bool>(type: "bit", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Campuses", x => x.Id);
                    table.UniqueConstraint("AK_Campuses_InstitutionId_Id", x => new { x.InstitutionId, x.Id });
                    table.ForeignKey(
                        name: "FK_Campuses_Institutions_InstitutionId",
                        column: x => x.InstitutionId,
                        principalTable: "Institutions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "EducationLevelDefinitions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    DefaultName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    IsStandard = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EducationLevelDefinitions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "EnrollmentHistories",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InstitutionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EnrollmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Action = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    OccurredAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EnrollmentHistories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EnrollmentHistories_Enrollments_InstitutionId_EnrollmentId",
                        columns: x => new { x.InstitutionId, x.EnrollmentId },
                        principalTable: "Enrollments",
                        principalColumns: new[] { "InstitutionId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EnrollmentHistories_Institutions_InstitutionId",
                        column: x => x.InstitutionId,
                        principalTable: "Institutions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Guardians",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InstitutionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FirstName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    LastName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    PhoneNumber = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Guardians", x => x.Id);
                    table.UniqueConstraint("AK_Guardians_InstitutionId_Id", x => new { x.InstitutionId, x.Id });
                    table.ForeignKey(
                        name: "FK_Guardians_Institutions_InstitutionId",
                        column: x => x.InstitutionId,
                        principalTable: "Institutions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SubjectCatalogItems",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SubjectCatalogItems", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SubjectCatalogRequests",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InstitutionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProposedName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ReviewNotes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ReviewedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SubjectCatalogRequests", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SubjectCatalogRequests_Institutions_InstitutionId",
                        column: x => x.InstitutionId,
                        principalTable: "Institutions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StudentTransfers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InstitutionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FromCampusId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ToCampusId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EffectiveDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentTransfers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudentTransfers_Campuses_InstitutionId_FromCampusId",
                        columns: x => new { x.InstitutionId, x.FromCampusId },
                        principalTable: "Campuses",
                        principalColumns: new[] { "InstitutionId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentTransfers_Campuses_InstitutionId_ToCampusId",
                        columns: x => new { x.InstitutionId, x.ToCampusId },
                        principalTable: "Campuses",
                        principalColumns: new[] { "InstitutionId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentTransfers_Institutions_InstitutionId",
                        column: x => x.InstitutionId,
                        principalTable: "Institutions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentTransfers_Students_InstitutionId_StudentId",
                        columns: x => new { x.InstitutionId, x.StudentId },
                        principalTable: "Students",
                        principalColumns: new[] { "InstitutionId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "InstitutionEducationLevels",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InstitutionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StandardLevelId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Code = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    DisplayName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    IsEnabled = table.Column<bool>(type: "bit", nullable: false),
                    IsCustom = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InstitutionEducationLevels", x => x.Id);
                    table.UniqueConstraint("AK_InstitutionEducationLevels_InstitutionId_Id", x => new { x.InstitutionId, x.Id });
                    table.ForeignKey(
                        name: "FK_InstitutionEducationLevels_EducationLevelDefinitions_StandardLevelId",
                        column: x => x.StandardLevelId,
                        principalTable: "EducationLevelDefinitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InstitutionEducationLevels_Institutions_InstitutionId",
                        column: x => x.InstitutionId,
                        principalTable: "Institutions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StudentGuardians",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InstitutionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    GuardianId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Relationship = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    IsPrimary = table.Column<bool>(type: "bit", nullable: false),
                    IsApproved = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentGuardians", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudentGuardians_Guardians_InstitutionId_GuardianId",
                        columns: x => new { x.InstitutionId, x.GuardianId },
                        principalTable: "Guardians",
                        principalColumns: new[] { "InstitutionId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentGuardians_Institutions_InstitutionId",
                        column: x => x.InstitutionId,
                        principalTable: "Institutions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StudentGuardians_Students_InstitutionId_StudentId",
                        columns: x => new { x.InstitutionId, x.StudentId },
                        principalTable: "Students",
                        principalColumns: new[] { "InstitutionId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "InstitutionSubjects",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InstitutionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SubjectCatalogItemId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DisplayName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    IsEnabled = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InstitutionSubjects", x => x.Id);
                    table.UniqueConstraint("AK_InstitutionSubjects_InstitutionId_Id", x => new { x.InstitutionId, x.Id });
                    table.ForeignKey(
                        name: "FK_InstitutionSubjects_Institutions_InstitutionId",
                        column: x => x.InstitutionId,
                        principalTable: "Institutions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InstitutionSubjects_SubjectCatalogItems_SubjectCatalogItemId",
                        column: x => x.SubjectCatalogItemId,
                        principalTable: "SubjectCatalogItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "EducationGrades",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InstitutionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InstitutionEducationLevelId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EducationGrades", x => x.Id);
                    table.UniqueConstraint("AK_EducationGrades_InstitutionId_Id", x => new { x.InstitutionId, x.Id });
                    table.ForeignKey(
                        name: "FK_EducationGrades_InstitutionEducationLevels_InstitutionId_InstitutionEducationLevelId",
                        columns: x => new { x.InstitutionId, x.InstitutionEducationLevelId },
                        principalTable: "InstitutionEducationLevels",
                        principalColumns: new[] { "InstitutionId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EducationGrades_Institutions_InstitutionId",
                        column: x => x.InstitutionId,
                        principalTable: "Institutions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "EducationLevelDefinitions",
                columns: new[] { "Id", "Code", "DefaultName", "IsStandard", "SortOrder" },
                values: new object[,]
                {
                    { new Guid("10000000-0000-0000-0000-000000000001"), "INITIAL", "Inicial", true, 1 },
                    { new Guid("10000000-0000-0000-0000-000000000002"), "PRIMARY", "Primaria", true, 2 },
                    { new Guid("10000000-0000-0000-0000-000000000003"), "SECONDARY", "Secundaria", true, 3 },
                    { new Guid("10000000-0000-0000-0000-000000000004"), "TECHNICAL", "T\u00E9cnico", true, 4 },
                    { new Guid("10000000-0000-0000-0000-000000000005"), "HIGHER", "Superior", true, 5 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_CourseSections_InstitutionId_InstitutionSubjectId",
                table: "CourseSections",
                columns: new[] { "InstitutionId", "InstitutionSubjectId" });

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceSessions_InstitutionId_CourseSectionId_SessionDate_StartTime",
                table: "AttendanceSessions",
                columns: new[] { "InstitutionId", "CourseSectionId", "SessionDate", "StartTime" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Campuses_InstitutionId_Code",
                table: "Campuses",
                columns: new[] { "InstitutionId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EducationGrades_InstitutionId_InstitutionEducationLevelId_Code",
                table: "EducationGrades",
                columns: new[] { "InstitutionId", "InstitutionEducationLevelId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EducationLevelDefinitions_Code",
                table: "EducationLevelDefinitions",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EnrollmentHistories_InstitutionId_EnrollmentId",
                table: "EnrollmentHistories",
                columns: new[] { "InstitutionId", "EnrollmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_Guardians_InstitutionId_Email",
                table: "Guardians",
                columns: new[] { "InstitutionId", "Email" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_InstitutionEducationLevels_InstitutionId_Code",
                table: "InstitutionEducationLevels",
                columns: new[] { "InstitutionId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_InstitutionEducationLevels_StandardLevelId",
                table: "InstitutionEducationLevels",
                column: "StandardLevelId");

            migrationBuilder.CreateIndex(
                name: "IX_InstitutionSubjects_InstitutionId_SubjectCatalogItemId",
                table: "InstitutionSubjects",
                columns: new[] { "InstitutionId", "SubjectCatalogItemId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_InstitutionSubjects_SubjectCatalogItemId",
                table: "InstitutionSubjects",
                column: "SubjectCatalogItemId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentGuardians_InstitutionId_GuardianId",
                table: "StudentGuardians",
                columns: new[] { "InstitutionId", "GuardianId" });

            migrationBuilder.CreateIndex(
                name: "IX_StudentGuardians_InstitutionId_StudentId_GuardianId",
                table: "StudentGuardians",
                columns: new[] { "InstitutionId", "StudentId", "GuardianId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StudentTransfers_InstitutionId_FromCampusId",
                table: "StudentTransfers",
                columns: new[] { "InstitutionId", "FromCampusId" });

            migrationBuilder.CreateIndex(
                name: "IX_StudentTransfers_InstitutionId_StudentId",
                table: "StudentTransfers",
                columns: new[] { "InstitutionId", "StudentId" });

            migrationBuilder.CreateIndex(
                name: "IX_StudentTransfers_InstitutionId_ToCampusId",
                table: "StudentTransfers",
                columns: new[] { "InstitutionId", "ToCampusId" });

            migrationBuilder.CreateIndex(
                name: "IX_SubjectCatalogItems_Code",
                table: "SubjectCatalogItems",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SubjectCatalogRequests_InstitutionId",
                table: "SubjectCatalogRequests",
                column: "InstitutionId");            migrationBuilder.AddForeignKey(
                name: "FK_CourseSections_InstitutionSubjects_InstitutionId_InstitutionSubjectId",
                table: "CourseSections",
                columns: new[] { "InstitutionId", "InstitutionSubjectId" },
                principalTable: "InstitutionSubjects",
                principalColumns: new[] { "InstitutionId", "Id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {            migrationBuilder.DropForeignKey(
                name: "FK_CourseSections_InstitutionSubjects_InstitutionId_InstitutionSubjectId",
                table: "CourseSections");

            migrationBuilder.DropTable(
                name: "AttendanceSessions");

            migrationBuilder.DropTable(
                name: "EducationGrades");

            migrationBuilder.DropTable(
                name: "EnrollmentHistories");

            migrationBuilder.DropTable(
                name: "InstitutionSubjects");

            migrationBuilder.DropTable(
                name: "StudentGuardians");

            migrationBuilder.DropTable(
                name: "StudentTransfers");

            migrationBuilder.DropTable(
                name: "SubjectCatalogRequests");

            migrationBuilder.DropTable(
                name: "InstitutionEducationLevels");

            migrationBuilder.DropTable(
                name: "SubjectCatalogItems");

            migrationBuilder.DropTable(
                name: "Guardians");
            migrationBuilder.DropTable(
                name: "Campuses");

            migrationBuilder.DropTable(
                name: "EducationLevelDefinitions");

            migrationBuilder.DropIndex(
                name: "IX_CourseSections_InstitutionId_InstitutionSubjectId",
                table: "CourseSections");

            migrationBuilder.DropColumn(
                name: "InstitutionSubjectId",
                table: "CourseSections");
        }
    }
}
