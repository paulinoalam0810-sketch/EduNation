using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EduNation.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddInstitutionMemberAccountType : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AccountType",
                table: "UserInstitutions",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "Staff");

            migrationBuilder.Sql("""
                UPDATE membership
                SET AccountType = CASE
                    WHEN UPPER(membership.Role) = 'STUDENT' THEN 'Student'
                    WHEN UPPER(membership.Role) = 'TEACHER' THEN 'Teacher'
                    WHEN UPPER(membership.Role) IN ('GUARDIAN', 'PARENT') THEN 'Guardian'
                    WHEN EXISTS (
                        SELECT 1 FROM dbo.Students student
                        WHERE student.InstitutionId = membership.InstitutionId
                          AND LOWER(student.Email) = LOWER(appUser.Email)) THEN 'Student'
                    WHEN EXISTS (
                        SELECT 1 FROM dbo.Teachers teacher
                        WHERE teacher.InstitutionId = membership.InstitutionId
                          AND LOWER(teacher.Email) = LOWER(appUser.Email)) THEN 'Teacher'
                    WHEN EXISTS (
                        SELECT 1 FROM dbo.Guardians guardian
                        WHERE guardian.InstitutionId = membership.InstitutionId
                          AND LOWER(guardian.Email) = LOWER(appUser.Email)) THEN 'Guardian'
                    ELSE 'Staff'
                END
                FROM dbo.UserInstitutions AS membership
                INNER JOIN dbo.AspNetUsers AS appUser ON appUser.Id = membership.UserId;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AccountType",
                table: "UserInstitutions");
        }
    }
}
