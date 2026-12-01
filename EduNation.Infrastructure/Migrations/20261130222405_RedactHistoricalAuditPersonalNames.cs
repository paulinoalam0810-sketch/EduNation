using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EduNation.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RedactHistoricalAuditPersonalNames : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                UPDATE dbo.AuditLogs
                SET ChangedFields = JSON_MODIFY(
                    JSON_MODIFY(
                        JSON_MODIFY(
                            JSON_MODIFY(ChangedFields,
                                '$.changes.FirstName.before', '[redacted]'),
                            '$.changes.FirstName.after', '[redacted]'),
                        '$.changes.LastName.before', '[redacted]'),
                    '$.changes.LastName.after', '[redacted]')
                WHERE EntityType IN (N'Student', N'Teacher', N'Guardian')
                  AND ISJSON(ChangedFields) = 1
                  AND (
                      JSON_QUERY(ChangedFields, '$.changes.FirstName') IS NOT NULL
                      OR JSON_QUERY(ChangedFields, '$.changes.LastName') IS NOT NULL
                  );
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
