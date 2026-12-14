using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EduNation.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddInstitutionRowLevelSecurity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Create schema and runtime role in isolated dynamic batches. SQL Server
            // compiles static DDL in a batch before executing preceding statements.
            migrationBuilder.Sql("""
                IF SCHEMA_ID(N'Security') IS NULL
                    EXEC(N'CREATE SCHEMA [Security] AUTHORIZATION [dbo]');

                IF DATABASE_PRINCIPAL_ID(N'edunation_app_role') IS NULL
                    EXEC(N'CREATE ROLE [edunation_app_role] AUTHORIZATION [dbo]');
                """);

            migrationBuilder.Sql("""
                EXEC(N'
                    CREATE FUNCTION [Security].[fn_TenantInstitutionPredicate]
                    (
                        @InstitutionId uniqueidentifier
                    )
                    RETURNS TABLE
                    WITH SCHEMABINDING
                    AS
                    RETURN
                    (
                        SELECT 1 AS [AccessGranted]
                        WHERE
                            @InstitutionId IS NOT NULL
                            AND @InstitutionId =
                                TRY_CONVERT(uniqueidentifier, SESSION_CONTEXT(N''InstitutionId''))
                    );
                ');
                """);

            // CREATE SECURITY POLICY must also be dynamic so its schema reference
            // is resolved only after the Security schema and predicate function exist.
            migrationBuilder.Sql("""
                EXEC(N'
                    CREATE SECURITY POLICY [Security].[TenantIsolationPolicy]
                        ADD FILTER PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[Students],
                        ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[Students] AFTER INSERT,
                        ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[Students] AFTER UPDATE,
                        ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[Students] BEFORE UPDATE,
                        ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[Students] BEFORE DELETE,

                        ADD FILTER PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[Teachers],
                        ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[Teachers] AFTER INSERT,
                        ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[Teachers] AFTER UPDATE,
                        ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[Teachers] BEFORE UPDATE,
                        ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[Teachers] BEFORE DELETE,

                        ADD FILTER PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[Courses],
                        ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[Courses] AFTER INSERT,
                        ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[Courses] AFTER UPDATE,
                        ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[Courses] BEFORE UPDATE,
                        ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[Courses] BEFORE DELETE,

                        ADD FILTER PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[AcademicPeriods],
                        ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[AcademicPeriods] AFTER INSERT,
                        ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[AcademicPeriods] AFTER UPDATE,
                        ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[AcademicPeriods] BEFORE UPDATE,
                        ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[AcademicPeriods] BEFORE DELETE,

                        ADD FILTER PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[CourseSections],
                        ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[CourseSections] AFTER INSERT,
                        ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[CourseSections] AFTER UPDATE,
                        ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[CourseSections] BEFORE UPDATE,
                        ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[CourseSections] BEFORE DELETE,

                        ADD FILTER PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[Enrollments],
                        ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[Enrollments] AFTER INSERT,
                        ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[Enrollments] AFTER UPDATE,
                        ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[Enrollments] BEFORE UPDATE,
                        ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[Enrollments] BEFORE DELETE,

                        ADD FILTER PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[Attendances],
                        ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[Attendances] AFTER INSERT,
                        ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[Attendances] AFTER UPDATE,
                        ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[Attendances] BEFORE UPDATE,
                        ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[Attendances] BEFORE DELETE,

                        ADD FILTER PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[Evaluations],
                        ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[Evaluations] AFTER INSERT,
                        ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[Evaluations] AFTER UPDATE,
                        ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[Evaluations] BEFORE UPDATE,
                        ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[Evaluations] BEFORE DELETE,

                        ADD FILTER PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[Grades],
                        ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[Grades] AFTER INSERT,
                        ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[Grades] AFTER UPDATE,
                        ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[Grades] BEFORE UPDATE,
                        ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[Grades] BEFORE DELETE
                    WITH (STATE = ON, SCHEMABINDING = ON);
                ');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP SECURITY POLICY [Security].[TenantIsolationPolicy];
                """);

            migrationBuilder.Sql("""
                DROP FUNCTION [Security].[fn_TenantInstitutionPredicate];
                """);

            migrationBuilder.Sql("""
                DROP SCHEMA [Security];
                """);
        }
    }
}
