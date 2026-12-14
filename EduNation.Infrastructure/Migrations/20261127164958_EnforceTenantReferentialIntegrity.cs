using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EduNation.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class EnforceTenantReferentialIntegrity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
IF EXISTS (SELECT 1 FROM Students WHERE InstitutionId IS NULL)
    THROW 51000, 'Students contain records without an InstitutionId.', 1;
IF EXISTS (SELECT 1 FROM Teachers WHERE InstitutionId IS NULL)
    THROW 51000, 'Teachers contain records without an InstitutionId.', 1;
IF EXISTS (SELECT 1 FROM Courses WHERE InstitutionId IS NULL)
    THROW 51000, 'Courses contain records without an InstitutionId.', 1;
IF EXISTS (SELECT 1 FROM AcademicPeriods WHERE InstitutionId IS NULL)
    THROW 51000, 'AcademicPeriods contain records without an InstitutionId.', 1;
IF EXISTS (SELECT 1 FROM CourseSections WHERE InstitutionId IS NULL)
    THROW 51000, 'CourseSections contain records without an InstitutionId.', 1;
IF EXISTS (SELECT 1 FROM Enrollments WHERE InstitutionId IS NULL)
    THROW 51000, 'Enrollments contain records without an InstitutionId.', 1;
IF EXISTS (SELECT 1 FROM Attendances WHERE InstitutionId IS NULL)
    THROW 51000, 'Attendances contain records without an InstitutionId.', 1;
IF EXISTS (SELECT 1 FROM Evaluations WHERE InstitutionId IS NULL)
    THROW 51000, 'Evaluations contain records without an InstitutionId.', 1;
IF EXISTS (SELECT 1 FROM Grades WHERE InstitutionId IS NULL)
    THROW 51000, 'Grades contain records without an InstitutionId.', 1;

EXEC sys.sp_executesql N'
UPDATE enrollment
SET CourseSectionId = (
    SELECT TOP (1) section.Id
    FROM CourseSections AS section
    WHERE section.InstitutionId = enrollment.InstitutionId
      AND section.CourseId = enrollment.CourseId
      AND section.AcademicPeriodId = enrollment.AcademicPeriodId
    ORDER BY section.Id
)
FROM Enrollments AS enrollment
WHERE enrollment.CourseSectionId IS NULL
  AND (
      SELECT COUNT(*)
      FROM CourseSections AS section
      WHERE section.InstitutionId = enrollment.InstitutionId
        AND section.CourseId = enrollment.CourseId
        AND section.AcademicPeriodId = enrollment.AcademicPeriodId
  ) = 1;
';

IF EXISTS (SELECT 1 FROM Enrollments WHERE CourseSectionId IS NULL)
    THROW 51000, 'Some enrollments cannot be linked to exactly one course section. Resolve them before applying this migration.', 1;

IF EXISTS (
    SELECT 1 FROM CourseSections section
    JOIN Courses course ON course.Id = section.CourseId
    WHERE section.InstitutionId <> course.InstitutionId
)
    THROW 51000, 'Cross-institution CourseSection-to-Course references exist.', 1;
IF EXISTS (
    SELECT 1 FROM CourseSections section
    JOIN AcademicPeriods period ON period.Id = section.AcademicPeriodId
    WHERE section.InstitutionId <> period.InstitutionId
)
    THROW 51000, 'Cross-institution CourseSection-to-AcademicPeriod references exist.', 1;
IF EXISTS (
    SELECT 1 FROM CourseSections section
    JOIN Teachers teacher ON teacher.Id = section.TeacherId
    WHERE section.TeacherId IS NOT NULL AND section.InstitutionId <> teacher.InstitutionId
)
    THROW 51000, 'Cross-institution CourseSection-to-Teacher references exist.', 1;
IF EXISTS (
    SELECT 1 FROM Enrollments enrollment
    JOIN Students student ON student.Id = enrollment.StudentId
    WHERE enrollment.InstitutionId <> student.InstitutionId
)
    THROW 51000, 'Cross-institution Enrollment-to-Student references exist.', 1;
IF EXISTS (
    SELECT 1 FROM Enrollments enrollment
    JOIN CourseSections section ON section.Id = enrollment.CourseSectionId
    WHERE enrollment.InstitutionId <> section.InstitutionId
)
    THROW 51000, 'Cross-institution Enrollment-to-CourseSection references exist.', 1;
IF EXISTS (
    SELECT 1 FROM Attendances attendance
    JOIN Enrollments enrollment ON enrollment.Id = attendance.EnrollmentId
    WHERE attendance.InstitutionId <> enrollment.InstitutionId
)
    THROW 51000, 'Cross-institution Attendance-to-Enrollment references exist.', 1;
IF EXISTS (
    SELECT 1 FROM Evaluations evaluation
    JOIN CourseSections section ON section.Id = evaluation.CourseSectionId
    WHERE evaluation.InstitutionId <> section.InstitutionId
)
    THROW 51000, 'Cross-institution Evaluation-to-CourseSection references exist.', 1;
IF EXISTS (
    SELECT 1 FROM Grades grade
    JOIN Evaluations evaluation ON evaluation.Id = grade.EvaluationId
    WHERE grade.InstitutionId <> evaluation.InstitutionId
)
    THROW 51000, 'Cross-institution Grade-to-Evaluation references exist.', 1;
IF EXISTS (
    SELECT 1 FROM Grades grade
    JOIN Enrollments enrollment ON enrollment.Id = grade.EnrollmentId
    WHERE grade.InstitutionId <> enrollment.InstitutionId
)
    THROW 51000, 'Cross-institution Grade-to-Enrollment references exist.', 1;
");

            migrationBuilder.DropForeignKey(
                name: "FK_Attendances_Enrollments_EnrollmentId",
                table: "Attendances");

            migrationBuilder.DropForeignKey(
                name: "FK_CourseSections_AcademicPeriods_AcademicPeriodId",
                table: "CourseSections");

            migrationBuilder.DropForeignKey(
                name: "FK_CourseSections_Courses_CourseId",
                table: "CourseSections");

            migrationBuilder.DropForeignKey(
                name: "FK_CourseSections_Teachers_TeacherId",
                table: "CourseSections");

            migrationBuilder.DropForeignKey(
                name: "FK_Enrollments_CourseSections_CourseSectionId",
                table: "Enrollments");

            migrationBuilder.DropForeignKey(
                name: "FK_Enrollments_Students_StudentId",
                table: "Enrollments");

            migrationBuilder.DropForeignKey(
                name: "FK_Evaluations_CourseSections_CourseSectionId",
                table: "Evaluations");

            migrationBuilder.DropForeignKey(
                name: "FK_Grades_Enrollments_EnrollmentId",
                table: "Grades");

            migrationBuilder.DropForeignKey(
                name: "FK_Grades_Evaluations_EvaluationId",
                table: "Grades");

            migrationBuilder.DropIndex(
                name: "IX_Teachers_Email",
                table: "Teachers");

            migrationBuilder.DropIndex(
                name: "IX_Teachers_InstitutionId",
                table: "Teachers");

            migrationBuilder.DropIndex(
                name: "IX_Students_Email",
                table: "Students");

            migrationBuilder.DropIndex(
                name: "IX_Students_InstitutionId",
                table: "Students");

            migrationBuilder.DropIndex(
                name: "IX_Grades_EnrollmentId",
                table: "Grades");

            migrationBuilder.DropIndex(
                name: "IX_Grades_EvaluationId_EnrollmentId",
                table: "Grades");

            migrationBuilder.DropIndex(
                name: "IX_Grades_InstitutionId",
                table: "Grades");

            migrationBuilder.DropIndex(
                name: "IX_Evaluations_CourseSectionId",
                table: "Evaluations");

            migrationBuilder.DropIndex(
                name: "IX_Evaluations_InstitutionId",
                table: "Evaluations");

            migrationBuilder.DropIndex(
                name: "IX_Enrollments_CourseSectionId",
                table: "Enrollments");

            migrationBuilder.DropIndex(
                name: "IX_Enrollments_InstitutionId",
                table: "Enrollments");

            migrationBuilder.DropIndex(
                name: "IX_Enrollments_StudentId_CourseSectionId",
                table: "Enrollments");

            migrationBuilder.DropIndex(
                name: "IX_CourseSections_AcademicPeriodId",
                table: "CourseSections");

            migrationBuilder.DropIndex(
                name: "IX_CourseSections_CourseId_AcademicPeriodId_Code",
                table: "CourseSections");

            migrationBuilder.DropIndex(
                name: "IX_CourseSections_InstitutionId",
                table: "CourseSections");

            migrationBuilder.DropIndex(
                name: "IX_CourseSections_TeacherId",
                table: "CourseSections");

            migrationBuilder.DropIndex(
                name: "IX_Courses_Code",
                table: "Courses");

            migrationBuilder.DropIndex(
                name: "IX_Courses_InstitutionId",
                table: "Courses");

            migrationBuilder.DropIndex(
                name: "IX_Attendances_EnrollmentId_Date",
                table: "Attendances");

            migrationBuilder.DropIndex(
                name: "IX_Attendances_InstitutionId",
                table: "Attendances");

            migrationBuilder.DropIndex(
                name: "IX_AcademicPeriods_Code",
                table: "AcademicPeriods");

            migrationBuilder.DropIndex(
                name: "IX_AcademicPeriods_InstitutionId",
                table: "AcademicPeriods");

            migrationBuilder.DropColumn(
                name: "AcademicPeriodId",
                table: "Enrollments");

            migrationBuilder.DropColumn(
                name: "CourseId",
                table: "Enrollments");

            migrationBuilder.AlterColumn<Guid>(
                name: "InstitutionId",
                table: "Teachers",
                type: "uniqueidentifier",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "InstitutionId",
                table: "Students",
                type: "uniqueidentifier",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "InstitutionId",
                table: "Grades",
                type: "uniqueidentifier",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "InstitutionId",
                table: "Evaluations",
                type: "uniqueidentifier",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "InstitutionId",
                table: "Enrollments",
                type: "uniqueidentifier",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "CourseSectionId",
                table: "Enrollments",
                type: "uniqueidentifier",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "TeacherId",
                table: "CourseSections",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AlterColumn<Guid>(
                name: "InstitutionId",
                table: "CourseSections",
                type: "uniqueidentifier",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "InstitutionId",
                table: "Courses",
                type: "uniqueidentifier",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "InstitutionId",
                table: "Attendances",
                type: "uniqueidentifier",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "InstitutionId",
                table: "AcademicPeriods",
                type: "uniqueidentifier",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.AddUniqueConstraint(
                name: "AK_Teachers_InstitutionId_Id",
                table: "Teachers",
                columns: new[] { "InstitutionId", "Id" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_Students_InstitutionId_Id",
                table: "Students",
                columns: new[] { "InstitutionId", "Id" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_Grades_InstitutionId_Id",
                table: "Grades",
                columns: new[] { "InstitutionId", "Id" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_Evaluations_InstitutionId_Id",
                table: "Evaluations",
                columns: new[] { "InstitutionId", "Id" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_Enrollments_InstitutionId_Id",
                table: "Enrollments",
                columns: new[] { "InstitutionId", "Id" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_CourseSections_InstitutionId_Id",
                table: "CourseSections",
                columns: new[] { "InstitutionId", "Id" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_Courses_InstitutionId_Id",
                table: "Courses",
                columns: new[] { "InstitutionId", "Id" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_Attendances_InstitutionId_Id",
                table: "Attendances",
                columns: new[] { "InstitutionId", "Id" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_AcademicPeriods_InstitutionId_Id",
                table: "AcademicPeriods",
                columns: new[] { "InstitutionId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_Teachers_InstitutionId_Email",
                table: "Teachers",
                columns: new[] { "InstitutionId", "Email" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Students_InstitutionId_Email",
                table: "Students",
                columns: new[] { "InstitutionId", "Email" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Grades_InstitutionId_EnrollmentId",
                table: "Grades",
                columns: new[] { "InstitutionId", "EnrollmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_Grades_InstitutionId_EvaluationId_EnrollmentId",
                table: "Grades",
                columns: new[] { "InstitutionId", "EvaluationId", "EnrollmentId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Evaluations_InstitutionId_CourseSectionId",
                table: "Evaluations",
                columns: new[] { "InstitutionId", "CourseSectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_Enrollments_InstitutionId_CourseSectionId",
                table: "Enrollments",
                columns: new[] { "InstitutionId", "CourseSectionId" });

            migrationBuilder.CreateIndex(
                name: "IX_Enrollments_InstitutionId_StudentId_CourseSectionId",
                table: "Enrollments",
                columns: new[] { "InstitutionId", "StudentId", "CourseSectionId" },
                unique: true,
                filter: "[Status] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_CourseSections_InstitutionId_AcademicPeriodId",
                table: "CourseSections",
                columns: new[] { "InstitutionId", "AcademicPeriodId" });

            migrationBuilder.CreateIndex(
                name: "IX_CourseSections_InstitutionId_CourseId_AcademicPeriodId_Code",
                table: "CourseSections",
                columns: new[] { "InstitutionId", "CourseId", "AcademicPeriodId", "Code" },
                unique: true,
                filter: "[IsActive] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_CourseSections_InstitutionId_TeacherId",
                table: "CourseSections",
                columns: new[] { "InstitutionId", "TeacherId" });

            migrationBuilder.CreateIndex(
                name: "IX_Courses_InstitutionId_Code",
                table: "Courses",
                columns: new[] { "InstitutionId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Attendances_InstitutionId_EnrollmentId_Date",
                table: "Attendances",
                columns: new[] { "InstitutionId", "EnrollmentId", "Date" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AcademicPeriods_InstitutionId_Code",
                table: "AcademicPeriods",
                columns: new[] { "InstitutionId", "Code" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Attendances_Enrollments_InstitutionId_EnrollmentId",
                table: "Attendances",
                columns: new[] { "InstitutionId", "EnrollmentId" },
                principalTable: "Enrollments",
                principalColumns: new[] { "InstitutionId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_CourseSections_AcademicPeriods_InstitutionId_AcademicPeriodId",
                table: "CourseSections",
                columns: new[] { "InstitutionId", "AcademicPeriodId" },
                principalTable: "AcademicPeriods",
                principalColumns: new[] { "InstitutionId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_CourseSections_Courses_InstitutionId_CourseId",
                table: "CourseSections",
                columns: new[] { "InstitutionId", "CourseId" },
                principalTable: "Courses",
                principalColumns: new[] { "InstitutionId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_CourseSections_Teachers_InstitutionId_TeacherId",
                table: "CourseSections",
                columns: new[] { "InstitutionId", "TeacherId" },
                principalTable: "Teachers",
                principalColumns: new[] { "InstitutionId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Enrollments_CourseSections_InstitutionId_CourseSectionId",
                table: "Enrollments",
                columns: new[] { "InstitutionId", "CourseSectionId" },
                principalTable: "CourseSections",
                principalColumns: new[] { "InstitutionId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Enrollments_Students_InstitutionId_StudentId",
                table: "Enrollments",
                columns: new[] { "InstitutionId", "StudentId" },
                principalTable: "Students",
                principalColumns: new[] { "InstitutionId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Evaluations_CourseSections_InstitutionId_CourseSectionId",
                table: "Evaluations",
                columns: new[] { "InstitutionId", "CourseSectionId" },
                principalTable: "CourseSections",
                principalColumns: new[] { "InstitutionId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Grades_Enrollments_InstitutionId_EnrollmentId",
                table: "Grades",
                columns: new[] { "InstitutionId", "EnrollmentId" },
                principalTable: "Enrollments",
                principalColumns: new[] { "InstitutionId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Grades_Evaluations_InstitutionId_EvaluationId",
                table: "Grades",
                columns: new[] { "InstitutionId", "EvaluationId" },
                principalTable: "Evaluations",
                principalColumns: new[] { "InstitutionId", "Id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
IF EXISTS (SELECT 1 FROM CourseSections WHERE TeacherId IS NULL)
    THROW 51000, 'Cannot downgrade while course sections have no assigned teacher.', 1;
IF EXISTS (SELECT Email FROM Students GROUP BY Email HAVING COUNT(*) > 1)
    THROW 51000, 'Cannot downgrade: student emails are no longer globally unique.', 1;
IF EXISTS (SELECT Email FROM Teachers GROUP BY Email HAVING COUNT(*) > 1)
    THROW 51000, 'Cannot downgrade: teacher emails are no longer globally unique.', 1;
IF EXISTS (SELECT Code FROM Courses GROUP BY Code HAVING COUNT(*) > 1)
    THROW 51000, 'Cannot downgrade: course codes are no longer globally unique.', 1;
IF EXISTS (SELECT Code FROM AcademicPeriods GROUP BY Code HAVING COUNT(*) > 1)
    THROW 51000, 'Cannot downgrade: academic period codes are no longer globally unique.', 1;
");

            migrationBuilder.DropForeignKey(
                name: "FK_Attendances_Enrollments_InstitutionId_EnrollmentId",
                table: "Attendances");

            migrationBuilder.DropForeignKey(
                name: "FK_CourseSections_AcademicPeriods_InstitutionId_AcademicPeriodId",
                table: "CourseSections");

            migrationBuilder.DropForeignKey(
                name: "FK_CourseSections_Courses_InstitutionId_CourseId",
                table: "CourseSections");

            migrationBuilder.DropForeignKey(
                name: "FK_CourseSections_Teachers_InstitutionId_TeacherId",
                table: "CourseSections");

            migrationBuilder.DropForeignKey(
                name: "FK_Enrollments_CourseSections_InstitutionId_CourseSectionId",
                table: "Enrollments");

            migrationBuilder.DropForeignKey(
                name: "FK_Enrollments_Students_InstitutionId_StudentId",
                table: "Enrollments");

            migrationBuilder.DropForeignKey(
                name: "FK_Evaluations_CourseSections_InstitutionId_CourseSectionId",
                table: "Evaluations");

            migrationBuilder.DropForeignKey(
                name: "FK_Grades_Enrollments_InstitutionId_EnrollmentId",
                table: "Grades");

            migrationBuilder.DropForeignKey(
                name: "FK_Grades_Evaluations_InstitutionId_EvaluationId",
                table: "Grades");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_Teachers_InstitutionId_Id",
                table: "Teachers");

            migrationBuilder.DropIndex(
                name: "IX_Teachers_InstitutionId_Email",
                table: "Teachers");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_Students_InstitutionId_Id",
                table: "Students");

            migrationBuilder.DropIndex(
                name: "IX_Students_InstitutionId_Email",
                table: "Students");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_Grades_InstitutionId_Id",
                table: "Grades");

            migrationBuilder.DropIndex(
                name: "IX_Grades_InstitutionId_EnrollmentId",
                table: "Grades");

            migrationBuilder.DropIndex(
                name: "IX_Grades_InstitutionId_EvaluationId_EnrollmentId",
                table: "Grades");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_Evaluations_InstitutionId_Id",
                table: "Evaluations");

            migrationBuilder.DropIndex(
                name: "IX_Evaluations_InstitutionId_CourseSectionId",
                table: "Evaluations");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_Enrollments_InstitutionId_Id",
                table: "Enrollments");

            migrationBuilder.DropIndex(
                name: "IX_Enrollments_InstitutionId_CourseSectionId",
                table: "Enrollments");

            migrationBuilder.DropIndex(
                name: "IX_Enrollments_InstitutionId_StudentId_CourseSectionId",
                table: "Enrollments");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_CourseSections_InstitutionId_Id",
                table: "CourseSections");

            migrationBuilder.DropIndex(
                name: "IX_CourseSections_InstitutionId_AcademicPeriodId",
                table: "CourseSections");

            migrationBuilder.DropIndex(
                name: "IX_CourseSections_InstitutionId_CourseId_AcademicPeriodId_Code",
                table: "CourseSections");

            migrationBuilder.DropIndex(
                name: "IX_CourseSections_InstitutionId_TeacherId",
                table: "CourseSections");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_Courses_InstitutionId_Id",
                table: "Courses");

            migrationBuilder.DropIndex(
                name: "IX_Courses_InstitutionId_Code",
                table: "Courses");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_Attendances_InstitutionId_Id",
                table: "Attendances");

            migrationBuilder.DropIndex(
                name: "IX_Attendances_InstitutionId_EnrollmentId_Date",
                table: "Attendances");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_AcademicPeriods_InstitutionId_Id",
                table: "AcademicPeriods");

            migrationBuilder.DropIndex(
                name: "IX_AcademicPeriods_InstitutionId_Code",
                table: "AcademicPeriods");

            migrationBuilder.AlterColumn<Guid>(
                name: "InstitutionId",
                table: "Teachers",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AlterColumn<Guid>(
                name: "InstitutionId",
                table: "Students",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AlterColumn<Guid>(
                name: "InstitutionId",
                table: "Grades",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AlterColumn<Guid>(
                name: "InstitutionId",
                table: "Evaluations",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AlterColumn<Guid>(
                name: "InstitutionId",
                table: "Enrollments",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AlterColumn<Guid>(
                name: "CourseSectionId",
                table: "Enrollments",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AddColumn<Guid>(
                name: "AcademicPeriodId",
                table: "Enrollments",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CourseId",
                table: "Enrollments",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.Sql(@"
UPDATE enrollment
SET CourseId = section.CourseId,
    AcademicPeriodId = section.AcademicPeriodId
FROM Enrollments AS enrollment
JOIN CourseSections AS section
    ON section.Id = enrollment.CourseSectionId
   AND section.InstitutionId = enrollment.InstitutionId;
");

            migrationBuilder.AlterColumn<Guid>(
                name: "TeacherId",
                table: "CourseSections",
                type: "uniqueidentifier",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "InstitutionId",
                table: "CourseSections",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AlterColumn<Guid>(
                name: "InstitutionId",
                table: "Courses",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AlterColumn<Guid>(
                name: "InstitutionId",
                table: "Attendances",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AlterColumn<Guid>(
                name: "InstitutionId",
                table: "AcademicPeriods",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.CreateIndex(
                name: "IX_Teachers_Email",
                table: "Teachers",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Teachers_InstitutionId",
                table: "Teachers",
                column: "InstitutionId");

            migrationBuilder.CreateIndex(
                name: "IX_Students_Email",
                table: "Students",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Students_InstitutionId",
                table: "Students",
                column: "InstitutionId");

            migrationBuilder.CreateIndex(
                name: "IX_Grades_EnrollmentId",
                table: "Grades",
                column: "EnrollmentId");

            migrationBuilder.CreateIndex(
                name: "IX_Grades_EvaluationId_EnrollmentId",
                table: "Grades",
                columns: new[] { "EvaluationId", "EnrollmentId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Grades_InstitutionId",
                table: "Grades",
                column: "InstitutionId");

            migrationBuilder.CreateIndex(
                name: "IX_Evaluations_CourseSectionId",
                table: "Evaluations",
                column: "CourseSectionId");

            migrationBuilder.CreateIndex(
                name: "IX_Evaluations_InstitutionId",
                table: "Evaluations",
                column: "InstitutionId");

            migrationBuilder.CreateIndex(
                name: "IX_Enrollments_CourseSectionId",
                table: "Enrollments",
                column: "CourseSectionId");

            migrationBuilder.CreateIndex(
                name: "IX_Enrollments_InstitutionId",
                table: "Enrollments",
                column: "InstitutionId");

            migrationBuilder.CreateIndex(
                name: "IX_Enrollments_StudentId_CourseSectionId",
                table: "Enrollments",
                columns: new[] { "StudentId", "CourseSectionId" },
                unique: true,
                filter: "[CourseSectionId] IS NOT NULL AND [Status] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_CourseSections_AcademicPeriodId",
                table: "CourseSections",
                column: "AcademicPeriodId");

            migrationBuilder.CreateIndex(
                name: "IX_CourseSections_CourseId_AcademicPeriodId_Code",
                table: "CourseSections",
                columns: new[] { "CourseId", "AcademicPeriodId", "Code" },
                unique: true,
                filter: "[IsActive] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_CourseSections_InstitutionId",
                table: "CourseSections",
                column: "InstitutionId");

            migrationBuilder.CreateIndex(
                name: "IX_CourseSections_TeacherId",
                table: "CourseSections",
                column: "TeacherId");

            migrationBuilder.CreateIndex(
                name: "IX_Courses_Code",
                table: "Courses",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Courses_InstitutionId",
                table: "Courses",
                column: "InstitutionId");

            migrationBuilder.CreateIndex(
                name: "IX_Attendances_EnrollmentId_Date",
                table: "Attendances",
                columns: new[] { "EnrollmentId", "Date" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Attendances_InstitutionId",
                table: "Attendances",
                column: "InstitutionId");

            migrationBuilder.CreateIndex(
                name: "IX_AcademicPeriods_Code",
                table: "AcademicPeriods",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AcademicPeriods_InstitutionId",
                table: "AcademicPeriods",
                column: "InstitutionId");

            migrationBuilder.AddForeignKey(
                name: "FK_Attendances_Enrollments_EnrollmentId",
                table: "Attendances",
                column: "EnrollmentId",
                principalTable: "Enrollments",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_CourseSections_AcademicPeriods_AcademicPeriodId",
                table: "CourseSections",
                column: "AcademicPeriodId",
                principalTable: "AcademicPeriods",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_CourseSections_Courses_CourseId",
                table: "CourseSections",
                column: "CourseId",
                principalTable: "Courses",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_CourseSections_Teachers_TeacherId",
                table: "CourseSections",
                column: "TeacherId",
                principalTable: "Teachers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Enrollments_CourseSections_CourseSectionId",
                table: "Enrollments",
                column: "CourseSectionId",
                principalTable: "CourseSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Enrollments_Students_StudentId",
                table: "Enrollments",
                column: "StudentId",
                principalTable: "Students",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Evaluations_CourseSections_CourseSectionId",
                table: "Evaluations",
                column: "CourseSectionId",
                principalTable: "CourseSections",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Grades_Enrollments_EnrollmentId",
                table: "Grades",
                column: "EnrollmentId",
                principalTable: "Enrollments",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Grades_Evaluations_EvaluationId",
                table: "Grades",
                column: "EvaluationId",
                principalTable: "Evaluations",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
