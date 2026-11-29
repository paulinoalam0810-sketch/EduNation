SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET NUMERIC_ROUNDABORT OFF;
SET QUOTED_IDENTIFIER ON;
GO
BEGIN TRANSACTION;
DROP INDEX [IX_Attendances_InstitutionId_EnrollmentId_Date] ON [Attendances];

CREATE UNIQUE INDEX [IX_Attendances_InstitutionId_EnrollmentId_AttendanceSessionId] ON [Attendances] ([InstitutionId], [EnrollmentId], [AttendanceSessionId]) WHERE [AttendanceSessionId] IS NOT NULL;

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261127205230_Stage4AttendanceMultipleSessions', N'10.0.14');

COMMIT;
GO

BEGIN TRANSACTION;
CREATE UNIQUE INDEX [IX_Attendances_InstitutionId_EnrollmentId_Date] ON [Attendances] ([InstitutionId], [EnrollmentId], [Date]) WHERE [AttendanceSessionId] IS NULL;

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261127205313_PreserveLegacyAttendanceUniqueness', N'10.0.14');

COMMIT;
GO

BEGIN TRANSACTION;
UPDATE [EducationLevelDefinitions] SET [DefaultName] = N'Técnico'
WHERE [Id] = '10000000-0000-0000-0000-000000000004';
SELECT @@ROWCOUNT;


INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261127205541_Stage4ModelAlignment', N'10.0.14');

COMMIT;
GO

BEGIN TRANSACTION;
ALTER TABLE [Students] ADD [CampusId] uniqueidentifier NULL;

ALTER TABLE [Evaluations] ADD [IsPublished] bit NOT NULL DEFAULT CAST(0 AS bit);

ALTER TABLE [Evaluations] ADD [PublishedAt] datetimeoffset NULL;

CREATE INDEX [IX_Students_InstitutionId_CampusId] ON [Students] ([InstitutionId], [CampusId]);

ALTER TABLE [Students] ADD CONSTRAINT [FK_Students_Campuses_InstitutionId_CampusId] FOREIGN KEY ([InstitutionId], [CampusId]) REFERENCES [Campuses] ([InstitutionId], [Id]) ON DELETE NO ACTION;

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261127210521_Stage4CampusAndEvaluationPublication', N'10.0.14');

COMMIT;
GO

BEGIN TRANSACTION;
CREATE TABLE [AuditLogs] (
    [Id] uniqueidentifier NOT NULL,
    [InstitutionId] uniqueidentifier NOT NULL,
    [ActorUserId] nvarchar(256) NOT NULL,
    [EntityType] nvarchar(150) NOT NULL,
    [EntityId] nvarchar(100) NOT NULL,
    [Action] nvarchar(20) NOT NULL,
    [ChangedFields] nvarchar(2000) NOT NULL,
    [OccurredAt] datetimeoffset NOT NULL,
    CONSTRAINT [PK_AuditLogs] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_AuditLogs_Institutions_InstitutionId] FOREIGN KEY ([InstitutionId]) REFERENCES [Institutions] ([Id]) ON DELETE NO ACTION
);

CREATE UNIQUE INDEX [IX_Campuses_InstitutionId] ON [Campuses] ([InstitutionId]) WHERE [IsMain] = 1;

CREATE INDEX [IX_AuditLogs_InstitutionId_EntityType_EntityId] ON [AuditLogs] ([InstitutionId], [EntityType], [EntityId]);

CREATE INDEX [IX_AuditLogs_InstitutionId_OccurredAt] ON [AuditLogs] ([InstitutionId], [OccurredAt]);

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261127211213_Stage4AcademicAuditLog', N'10.0.14');

COMMIT;
GO

BEGIN TRANSACTION;
CREATE UNIQUE INDEX [IX_StudentGuardians_InstitutionId_StudentId] ON [StudentGuardians] ([InstitutionId], [StudentId]) WHERE [IsPrimary] = 1;

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261127211645_Stage4SinglePrimaryGuardian', N'10.0.14');

COMMIT;
GO

BEGIN TRANSACTION;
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

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261127211914_Stage4EnableAcademicRls', N'10.0.14');

COMMIT;
GO
