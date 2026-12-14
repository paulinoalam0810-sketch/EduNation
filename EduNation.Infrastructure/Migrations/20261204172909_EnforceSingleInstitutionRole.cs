using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EduNation.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class EnforceSingleInstitutionRole : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Preserve the role shown by the legacy membership record. If it does not
            // match an assignment, retain one deterministic role before adding the constraint.
            migrationBuilder.Sql(@"
ALTER SECURITY POLICY [Security].[TenantIsolationPolicy] WITH (STATE = OFF);

;WITH RankedAssignments AS
(
    SELECT assignment.UserId, assignment.InstitutionId, assignment.InstitutionRoleId,
           ROW_NUMBER() OVER
           (
               PARTITION BY assignment.UserId, assignment.InstitutionId
               ORDER BY CASE WHEN UPPER(role.Name) = UPPER(membership.Role) THEN 0 ELSE 1 END,
                        role.NormalizedName, role.Id
           ) AS RowNumber
    FROM dbo.UserInstitutionRoles AS assignment
    INNER JOIN dbo.UserInstitutions AS membership
        ON membership.UserId = assignment.UserId
       AND membership.InstitutionId = assignment.InstitutionId
    INNER JOIN dbo.InstitutionRoles AS role
        ON role.InstitutionId = assignment.InstitutionId
       AND role.Id = assignment.InstitutionRoleId
)
DELETE assignment
FROM dbo.UserInstitutionRoles AS assignment
INNER JOIN RankedAssignments AS ranked
    ON ranked.UserId = assignment.UserId
   AND ranked.InstitutionId = assignment.InstitutionId
   AND ranked.InstitutionRoleId = assignment.InstitutionRoleId
WHERE ranked.RowNumber > 1;



;WITH RemainingAssignments AS
(
    SELECT assignment.UserId, assignment.InstitutionId, role.Name AS RoleName,
           ROW_NUMBER() OVER
           (
               PARTITION BY assignment.UserId, assignment.InstitutionId
               ORDER BY role.NormalizedName, role.Id
           ) AS RowNumber
    FROM dbo.UserInstitutionRoles AS assignment
    INNER JOIN dbo.InstitutionRoles AS role
        ON role.InstitutionId = assignment.InstitutionId
       AND role.Id = assignment.InstitutionRoleId
)
UPDATE membership
SET Role = remaining.RoleName
FROM dbo.UserInstitutions AS membership
INNER JOIN RemainingAssignments AS remaining
    ON remaining.UserId = membership.UserId
   AND remaining.InstitutionId = membership.InstitutionId
WHERE remaining.RowNumber = 1
  AND membership.Role <> remaining.RoleName;

ALTER SECURITY POLICY [Security].[TenantIsolationPolicy] WITH (STATE = ON);
");

            migrationBuilder.CreateIndex(
                name: "IX_UserInstitutionRoles_UserId_InstitutionId",
                table: "UserInstitutionRoles",
                columns: new[] { "UserId", "InstitutionId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_UserInstitutionRoles_UserId_InstitutionId",
                table: "UserInstitutionRoles");
        }
    }
}