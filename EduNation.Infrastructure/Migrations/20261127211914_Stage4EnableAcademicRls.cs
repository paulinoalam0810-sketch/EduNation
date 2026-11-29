using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EduNation.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Stage4EnableAcademicRls : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF DATABASE_PRINCIPAL_ID(N'edunation_app_role') IS NULL
                    CREATE ROLE [edunation_app_role] AUTHORIZATION [dbo];
                ALTER SECURITY POLICY [Security].[TenantIsolationPolicy]
                    ADD FILTER PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[AttendanceSessions],
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[AttendanceSessions] AFTER INSERT,
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[AttendanceSessions] AFTER UPDATE,
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[AttendanceSessions] BEFORE UPDATE,
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[AttendanceSessions] BEFORE DELETE,
                    ADD FILTER PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[Campuses],
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[Campuses] AFTER INSERT,
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[Campuses] AFTER UPDATE,
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[Campuses] BEFORE UPDATE,
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[Campuses] BEFORE DELETE,
                    ADD FILTER PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[EnrollmentHistories],
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[EnrollmentHistories] AFTER INSERT,
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[EnrollmentHistories] AFTER UPDATE,
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[EnrollmentHistories] BEFORE UPDATE,
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[EnrollmentHistories] BEFORE DELETE,
                    ADD FILTER PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[Guardians],
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[Guardians] AFTER INSERT,
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[Guardians] AFTER UPDATE,
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[Guardians] BEFORE UPDATE,
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[Guardians] BEFORE DELETE,
                    ADD FILTER PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[SubjectCatalogRequests],
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[SubjectCatalogRequests] AFTER INSERT,
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[SubjectCatalogRequests] AFTER UPDATE,
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[SubjectCatalogRequests] BEFORE UPDATE,
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[SubjectCatalogRequests] BEFORE DELETE,
                    ADD FILTER PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[StudentTransfers],
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[StudentTransfers] AFTER INSERT,
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[StudentTransfers] AFTER UPDATE,
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[StudentTransfers] BEFORE UPDATE,
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[StudentTransfers] BEFORE DELETE,
                    ADD FILTER PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionEducationLevels],
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionEducationLevels] AFTER INSERT,
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionEducationLevels] AFTER UPDATE,
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionEducationLevels] BEFORE UPDATE,
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionEducationLevels] BEFORE DELETE,
                    ADD FILTER PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[StudentGuardians],
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[StudentGuardians] AFTER INSERT,
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[StudentGuardians] AFTER UPDATE,
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[StudentGuardians] BEFORE UPDATE,
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[StudentGuardians] BEFORE DELETE,
                    ADD FILTER PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionSubjects],
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionSubjects] AFTER INSERT,
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionSubjects] AFTER UPDATE,
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionSubjects] BEFORE UPDATE,
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionSubjects] BEFORE DELETE,
                    ADD FILTER PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[EducationGrades],
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[EducationGrades] AFTER INSERT,
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[EducationGrades] AFTER UPDATE,
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[EducationGrades] BEFORE UPDATE,
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[EducationGrades] BEFORE DELETE,
                    ADD FILTER PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[AuditLogs],
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[AuditLogs] AFTER INSERT,
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[AuditLogs] AFTER UPDATE,
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[AuditLogs] BEFORE UPDATE,
                    ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[AuditLogs] BEFORE DELETE;
                GRANT SELECT, INSERT, UPDATE, DELETE ON OBJECT::[dbo].[AttendanceSessions] TO [edunation_app_role];
                GRANT SELECT, INSERT, UPDATE, DELETE ON OBJECT::[dbo].[Campuses] TO [edunation_app_role];
                GRANT SELECT, INSERT ON OBJECT::[dbo].[EnrollmentHistories] TO [edunation_app_role];
                GRANT SELECT, INSERT, UPDATE, DELETE ON OBJECT::[dbo].[Guardians] TO [edunation_app_role];
                GRANT SELECT ON OBJECT::[dbo].[EducationLevelDefinitions] TO [edunation_app_role];
                GRANT SELECT, INSERT, UPDATE, DELETE ON OBJECT::[dbo].[InstitutionEducationLevels] TO [edunation_app_role];
                GRANT SELECT, INSERT, UPDATE, DELETE ON OBJECT::[dbo].[EducationGrades] TO [edunation_app_role];
                GRANT SELECT, INSERT ON OBJECT::[dbo].[SubjectCatalogItems] TO [edunation_app_role];
                GRANT SELECT, INSERT, UPDATE, DELETE ON OBJECT::[dbo].[InstitutionSubjects] TO [edunation_app_role];
                GRANT SELECT, INSERT, UPDATE ON OBJECT::[dbo].[SubjectCatalogRequests] TO [edunation_app_role];
                GRANT SELECT, INSERT ON OBJECT::[dbo].[StudentTransfers] TO [edunation_app_role];
                GRANT SELECT, INSERT, UPDATE ON OBJECT::[dbo].[StudentGuardians] TO [edunation_app_role];
                GRANT SELECT, INSERT ON OBJECT::[dbo].[AuditLogs] TO [edunation_app_role];
                """);

        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                ALTER SECURITY POLICY [Security].[TenantIsolationPolicy]
                    DROP FILTER PREDICATE ON [dbo].[AttendanceSessions], DROP BLOCK PREDICATE ON [dbo].[AttendanceSessions] AFTER INSERT, DROP BLOCK PREDICATE ON [dbo].[AttendanceSessions] AFTER UPDATE, DROP BLOCK PREDICATE ON [dbo].[AttendanceSessions] BEFORE UPDATE, DROP BLOCK PREDICATE ON [dbo].[AttendanceSessions] BEFORE DELETE,
                    DROP FILTER PREDICATE ON [dbo].[Campuses], DROP BLOCK PREDICATE ON [dbo].[Campuses] AFTER INSERT, DROP BLOCK PREDICATE ON [dbo].[Campuses] AFTER UPDATE, DROP BLOCK PREDICATE ON [dbo].[Campuses] BEFORE UPDATE, DROP BLOCK PREDICATE ON [dbo].[Campuses] BEFORE DELETE,
                    DROP FILTER PREDICATE ON [dbo].[EnrollmentHistories], DROP BLOCK PREDICATE ON [dbo].[EnrollmentHistories] AFTER INSERT, DROP BLOCK PREDICATE ON [dbo].[EnrollmentHistories] AFTER UPDATE, DROP BLOCK PREDICATE ON [dbo].[EnrollmentHistories] BEFORE UPDATE, DROP BLOCK PREDICATE ON [dbo].[EnrollmentHistories] BEFORE DELETE,
                    DROP FILTER PREDICATE ON [dbo].[Guardians], DROP BLOCK PREDICATE ON [dbo].[Guardians] AFTER INSERT, DROP BLOCK PREDICATE ON [dbo].[Guardians] AFTER UPDATE, DROP BLOCK PREDICATE ON [dbo].[Guardians] BEFORE UPDATE, DROP BLOCK PREDICATE ON [dbo].[Guardians] BEFORE DELETE,
                    DROP FILTER PREDICATE ON [dbo].[SubjectCatalogRequests], DROP BLOCK PREDICATE ON [dbo].[SubjectCatalogRequests] AFTER INSERT, DROP BLOCK PREDICATE ON [dbo].[SubjectCatalogRequests] AFTER UPDATE, DROP BLOCK PREDICATE ON [dbo].[SubjectCatalogRequests] BEFORE UPDATE, DROP BLOCK PREDICATE ON [dbo].[SubjectCatalogRequests] BEFORE DELETE,
                    DROP FILTER PREDICATE ON [dbo].[StudentTransfers], DROP BLOCK PREDICATE ON [dbo].[StudentTransfers] AFTER INSERT, DROP BLOCK PREDICATE ON [dbo].[StudentTransfers] AFTER UPDATE, DROP BLOCK PREDICATE ON [dbo].[StudentTransfers] BEFORE UPDATE, DROP BLOCK PREDICATE ON [dbo].[StudentTransfers] BEFORE DELETE,
                    DROP FILTER PREDICATE ON [dbo].[InstitutionEducationLevels], DROP BLOCK PREDICATE ON [dbo].[InstitutionEducationLevels] AFTER INSERT, DROP BLOCK PREDICATE ON [dbo].[InstitutionEducationLevels] AFTER UPDATE, DROP BLOCK PREDICATE ON [dbo].[InstitutionEducationLevels] BEFORE UPDATE, DROP BLOCK PREDICATE ON [dbo].[InstitutionEducationLevels] BEFORE DELETE,
                    DROP FILTER PREDICATE ON [dbo].[StudentGuardians], DROP BLOCK PREDICATE ON [dbo].[StudentGuardians] AFTER INSERT, DROP BLOCK PREDICATE ON [dbo].[StudentGuardians] AFTER UPDATE, DROP BLOCK PREDICATE ON [dbo].[StudentGuardians] BEFORE UPDATE, DROP BLOCK PREDICATE ON [dbo].[StudentGuardians] BEFORE DELETE,
                    DROP FILTER PREDICATE ON [dbo].[InstitutionSubjects], DROP BLOCK PREDICATE ON [dbo].[InstitutionSubjects] AFTER INSERT, DROP BLOCK PREDICATE ON [dbo].[InstitutionSubjects] AFTER UPDATE, DROP BLOCK PREDICATE ON [dbo].[InstitutionSubjects] BEFORE UPDATE, DROP BLOCK PREDICATE ON [dbo].[InstitutionSubjects] BEFORE DELETE,
                    DROP FILTER PREDICATE ON [dbo].[EducationGrades], DROP BLOCK PREDICATE ON [dbo].[EducationGrades] AFTER INSERT, DROP BLOCK PREDICATE ON [dbo].[EducationGrades] AFTER UPDATE, DROP BLOCK PREDICATE ON [dbo].[EducationGrades] BEFORE UPDATE, DROP BLOCK PREDICATE ON [dbo].[EducationGrades] BEFORE DELETE,
                    DROP FILTER PREDICATE ON [dbo].[AuditLogs], DROP BLOCK PREDICATE ON [dbo].[AuditLogs] AFTER INSERT, DROP BLOCK PREDICATE ON [dbo].[AuditLogs] AFTER UPDATE, DROP BLOCK PREDICATE ON [dbo].[AuditLogs] BEFORE UPDATE, DROP BLOCK PREDICATE ON [dbo].[AuditLogs] BEFORE DELETE;
                REVOKE SELECT, INSERT, UPDATE, DELETE ON OBJECT::[dbo].[AttendanceSessions] FROM [edunation_app_role];
                REVOKE SELECT, INSERT, UPDATE, DELETE ON OBJECT::[dbo].[Campuses] FROM [edunation_app_role];
                REVOKE SELECT, INSERT ON OBJECT::[dbo].[EnrollmentHistories] FROM [edunation_app_role];
                REVOKE SELECT, INSERT, UPDATE, DELETE ON OBJECT::[dbo].[Guardians] FROM [edunation_app_role];
                REVOKE SELECT ON OBJECT::[dbo].[EducationLevelDefinitions] FROM [edunation_app_role];
                REVOKE SELECT, INSERT, UPDATE, DELETE ON OBJECT::[dbo].[InstitutionEducationLevels] FROM [edunation_app_role];
                REVOKE SELECT, INSERT, UPDATE, DELETE ON OBJECT::[dbo].[EducationGrades] FROM [edunation_app_role];
                REVOKE SELECT, INSERT ON OBJECT::[dbo].[SubjectCatalogItems] FROM [edunation_app_role];
                REVOKE SELECT, INSERT, UPDATE, DELETE ON OBJECT::[dbo].[InstitutionSubjects] FROM [edunation_app_role];
                REVOKE SELECT, INSERT, UPDATE ON OBJECT::[dbo].[SubjectCatalogRequests] FROM [edunation_app_role];
                REVOKE SELECT, INSERT ON OBJECT::[dbo].[StudentTransfers] FROM [edunation_app_role];
                REVOKE SELECT, INSERT, UPDATE ON OBJECT::[dbo].[StudentGuardians] FROM [edunation_app_role];
                REVOKE SELECT, INSERT ON OBJECT::[dbo].[AuditLogs] FROM [edunation_app_role];
                """);

        }
    }
}
