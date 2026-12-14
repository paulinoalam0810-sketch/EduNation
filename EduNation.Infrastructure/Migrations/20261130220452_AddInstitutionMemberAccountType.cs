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

            // Execute the backfill dynamically so SQL Server compiles it only after
            // the newly-added AccountType column exists.
            migrationBuilder.Sql("""
                EXEC sys.sp_executesql N'
                    UPDATE membership
                    SET AccountType = CASE
                        WHEN UPPER(membership.Role) = N''STUDENT'' THEN N''Student''
                        WHEN UPPER(membership.Role) = N''TEACHER'' THEN N''Teacher''
                        WHEN UPPER(membership.Role) IN (N''GUARDIAN'', N''PARENT'') THEN N''Guardian''
                        WHEN EXISTS (
                            SELECT 1 FROM dbo.Students student
                            WHERE student.InstitutionId = membership.InstitutionId
                              AND LOWER(student.Email) = LOWER(appUser.Email)) THEN N''Student''
                        WHEN EXISTS (
                            SELECT 1 FROM dbo.Teachers teacher
                            WHERE teacher.InstitutionId = membership.InstitutionId
                              AND LOWER(teacher.Email) = LOWER(appUser.Email)) THEN N''Teacher''
                        WHEN EXISTS (
                            SELECT 1 FROM dbo.Guardians guardian
                            WHERE guardian.InstitutionId = membership.InstitutionId
                              AND LOWER(guardian.Email) = LOWER(appUser.Email)) THEN N''Guardian''
                        ELSE N''Staff''
                    END
                    FROM dbo.UserInstitutions AS membership
                    INNER JOIN dbo.AspNetUsers AS appUser ON appUser.Id = membership.UserId;
                ';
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
