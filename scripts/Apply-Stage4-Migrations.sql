SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET NUMERIC_ROUNDABORT OFF;
SET QUOTED_IDENTIFIER ON;
GO
BEGIN TRANSACTION;
ALTER TABLE [CourseSections] ADD [InstitutionSubjectId] uniqueidentifier NULL;

CREATE TABLE [AttendanceSessions] (
    [Id] uniqueidentifier NOT NULL,
    [InstitutionId] uniqueidentifier NOT NULL,
    [CourseSectionId] uniqueidentifier NOT NULL,
    [SessionDate] date NOT NULL,
    [StartTime] time NOT NULL,
    [Topic] nvarchar(300) NULL,
    [CreatedAt] datetimeoffset NOT NULL,
    CONSTRAINT [PK_AttendanceSessions] PRIMARY KEY ([Id]),
    CONSTRAINT [AK_AttendanceSessions_InstitutionId_Id] UNIQUE ([InstitutionId], [Id]),
    CONSTRAINT [FK_AttendanceSessions_CourseSections_InstitutionId_CourseSectionId] FOREIGN KEY ([InstitutionId], [CourseSectionId]) REFERENCES [CourseSections] ([InstitutionId], [Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_AttendanceSessions_Institutions_InstitutionId] FOREIGN KEY ([InstitutionId]) REFERENCES [Institutions] ([Id]) ON DELETE NO ACTION
);

CREATE TABLE [Campuses] (
    [Id] uniqueidentifier NOT NULL,
    [InstitutionId] uniqueidentifier NOT NULL,
    [Code] nvarchar(32) NOT NULL,
    [Name] nvarchar(150) NOT NULL,
    [Address] nvarchar(500) NULL,
    [IsMain] bit NOT NULL,
    [IsActive] bit NOT NULL,
    [CreatedAt] datetimeoffset NOT NULL,
    CONSTRAINT [PK_Campuses] PRIMARY KEY ([Id]),
    CONSTRAINT [AK_Campuses_InstitutionId_Id] UNIQUE ([InstitutionId], [Id]),
    CONSTRAINT [FK_Campuses_Institutions_InstitutionId] FOREIGN KEY ([InstitutionId]) REFERENCES [Institutions] ([Id]) ON DELETE NO ACTION
);

CREATE TABLE [EducationLevelDefinitions] (
    [Id] uniqueidentifier NOT NULL,
    [Code] nvarchar(32) NOT NULL,
    [DefaultName] nvarchar(120) NOT NULL,
    [SortOrder] int NOT NULL,
    [IsStandard] bit NOT NULL,
    CONSTRAINT [PK_EducationLevelDefinitions] PRIMARY KEY ([Id])
);

CREATE TABLE [EnrollmentHistories] (
    [Id] uniqueidentifier NOT NULL,
    [InstitutionId] uniqueidentifier NOT NULL,
    [EnrollmentId] uniqueidentifier NOT NULL,
    [Action] nvarchar(50) NOT NULL,
    [Notes] nvarchar(1000) NULL,
    [OccurredAt] datetimeoffset NOT NULL,
    CONSTRAINT [PK_EnrollmentHistories] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_EnrollmentHistories_Enrollments_InstitutionId_EnrollmentId] FOREIGN KEY ([InstitutionId], [EnrollmentId]) REFERENCES [Enrollments] ([InstitutionId], [Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_EnrollmentHistories_Institutions_InstitutionId] FOREIGN KEY ([InstitutionId]) REFERENCES [Institutions] ([Id]) ON DELETE NO ACTION
);

CREATE TABLE [Guardians] (
    [Id] uniqueidentifier NOT NULL,
    [InstitutionId] uniqueidentifier NOT NULL,
    [FirstName] nvarchar(100) NOT NULL,
    [LastName] nvarchar(100) NOT NULL,
    [Email] nvarchar(256) NOT NULL,
    [PhoneNumber] nvarchar(32) NULL,
    [IsActive] bit NOT NULL,
    [CreatedAt] datetimeoffset NOT NULL,
    CONSTRAINT [PK_Guardians] PRIMARY KEY ([Id]),
    CONSTRAINT [AK_Guardians_InstitutionId_Id] UNIQUE ([InstitutionId], [Id]),
    CONSTRAINT [FK_Guardians_Institutions_InstitutionId] FOREIGN KEY ([InstitutionId]) REFERENCES [Institutions] ([Id]) ON DELETE NO ACTION
);

CREATE TABLE [SubjectCatalogItems] (
    [Id] uniqueidentifier NOT NULL,
    [Code] nvarchar(32) NOT NULL,
    [Name] nvarchar(150) NOT NULL,
    [Description] nvarchar(1000) NULL,
    [IsActive] bit NOT NULL,
    CONSTRAINT [PK_SubjectCatalogItems] PRIMARY KEY ([Id])
);

CREATE TABLE [SubjectCatalogRequests] (
    [Id] uniqueidentifier NOT NULL,
    [InstitutionId] uniqueidentifier NOT NULL,
    [ProposedName] nvarchar(150) NOT NULL,
    [Description] nvarchar(1000) NULL,
    [ReviewNotes] nvarchar(1000) NULL,
    [Status] nvarchar(20) NOT NULL,
    [CreatedAt] datetimeoffset NOT NULL,
    [ReviewedAt] datetimeoffset NULL,
    CONSTRAINT [PK_SubjectCatalogRequests] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_SubjectCatalogRequests_Institutions_InstitutionId] FOREIGN KEY ([InstitutionId]) REFERENCES [Institutions] ([Id]) ON DELETE NO ACTION
);

CREATE TABLE [StudentTransfers] (
    [Id] uniqueidentifier NOT NULL,
    [InstitutionId] uniqueidentifier NOT NULL,
    [StudentId] uniqueidentifier NOT NULL,
    [FromCampusId] uniqueidentifier NOT NULL,
    [ToCampusId] uniqueidentifier NOT NULL,
    [EffectiveDate] date NOT NULL,
    [Reason] nvarchar(1000) NULL,
    [CreatedAt] datetimeoffset NOT NULL,
    CONSTRAINT [PK_StudentTransfers] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_StudentTransfers_Campuses_InstitutionId_FromCampusId] FOREIGN KEY ([InstitutionId], [FromCampusId]) REFERENCES [Campuses] ([InstitutionId], [Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_StudentTransfers_Campuses_InstitutionId_ToCampusId] FOREIGN KEY ([InstitutionId], [ToCampusId]) REFERENCES [Campuses] ([InstitutionId], [Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_StudentTransfers_Institutions_InstitutionId] FOREIGN KEY ([InstitutionId]) REFERENCES [Institutions] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_StudentTransfers_Students_InstitutionId_StudentId] FOREIGN KEY ([InstitutionId], [StudentId]) REFERENCES [Students] ([InstitutionId], [Id]) ON DELETE NO ACTION
);

CREATE TABLE [InstitutionEducationLevels] (
    [Id] uniqueidentifier NOT NULL,
    [InstitutionId] uniqueidentifier NOT NULL,
    [StandardLevelId] uniqueidentifier NULL,
    [Code] nvarchar(32) NOT NULL,
    [DisplayName] nvarchar(120) NOT NULL,
    [SortOrder] int NOT NULL,
    [IsEnabled] bit NOT NULL,
    [IsCustom] bit NOT NULL,
    CONSTRAINT [PK_InstitutionEducationLevels] PRIMARY KEY ([Id]),
    CONSTRAINT [AK_InstitutionEducationLevels_InstitutionId_Id] UNIQUE ([InstitutionId], [Id]),
    CONSTRAINT [FK_InstitutionEducationLevels_EducationLevelDefinitions_StandardLevelId] FOREIGN KEY ([StandardLevelId]) REFERENCES [EducationLevelDefinitions] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_InstitutionEducationLevels_Institutions_InstitutionId] FOREIGN KEY ([InstitutionId]) REFERENCES [Institutions] ([Id]) ON DELETE NO ACTION
);

CREATE TABLE [StudentGuardians] (
    [Id] uniqueidentifier NOT NULL,
    [InstitutionId] uniqueidentifier NOT NULL,
    [StudentId] uniqueidentifier NOT NULL,
    [GuardianId] uniqueidentifier NOT NULL,
    [Relationship] nvarchar(50) NOT NULL,
    [IsPrimary] bit NOT NULL,
    [IsApproved] bit NOT NULL,
    [CreatedAt] datetimeoffset NOT NULL,
    CONSTRAINT [PK_StudentGuardians] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_StudentGuardians_Guardians_InstitutionId_GuardianId] FOREIGN KEY ([InstitutionId], [GuardianId]) REFERENCES [Guardians] ([InstitutionId], [Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_StudentGuardians_Institutions_InstitutionId] FOREIGN KEY ([InstitutionId]) REFERENCES [Institutions] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_StudentGuardians_Students_InstitutionId_StudentId] FOREIGN KEY ([InstitutionId], [StudentId]) REFERENCES [Students] ([InstitutionId], [Id]) ON DELETE NO ACTION
);

CREATE TABLE [InstitutionSubjects] (
    [Id] uniqueidentifier NOT NULL,
    [InstitutionId] uniqueidentifier NOT NULL,
    [SubjectCatalogItemId] uniqueidentifier NOT NULL,
    [DisplayName] nvarchar(150) NOT NULL,
    [IsEnabled] bit NOT NULL,
    CONSTRAINT [PK_InstitutionSubjects] PRIMARY KEY ([Id]),
    CONSTRAINT [AK_InstitutionSubjects_InstitutionId_Id] UNIQUE ([InstitutionId], [Id]),
    CONSTRAINT [FK_InstitutionSubjects_Institutions_InstitutionId] FOREIGN KEY ([InstitutionId]) REFERENCES [Institutions] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_InstitutionSubjects_SubjectCatalogItems_SubjectCatalogItemId] FOREIGN KEY ([SubjectCatalogItemId]) REFERENCES [SubjectCatalogItems] ([Id]) ON DELETE NO ACTION
);

CREATE TABLE [EducationGrades] (
    [Id] uniqueidentifier NOT NULL,
    [InstitutionId] uniqueidentifier NOT NULL,
    [InstitutionEducationLevelId] uniqueidentifier NOT NULL,
    [Code] nvarchar(32) NOT NULL,
    [Name] nvarchar(120) NOT NULL,
    [SortOrder] int NOT NULL,
    [IsActive] bit NOT NULL,
    CONSTRAINT [PK_EducationGrades] PRIMARY KEY ([Id]),
    CONSTRAINT [AK_EducationGrades_InstitutionId_Id] UNIQUE ([InstitutionId], [Id]),
    CONSTRAINT [FK_EducationGrades_InstitutionEducationLevels_InstitutionId_InstitutionEducationLevelId] FOREIGN KEY ([InstitutionId], [InstitutionEducationLevelId]) REFERENCES [InstitutionEducationLevels] ([InstitutionId], [Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_EducationGrades_Institutions_InstitutionId] FOREIGN KEY ([InstitutionId]) REFERENCES [Institutions] ([Id]) ON DELETE NO ACTION
);

IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Code', N'DefaultName', N'IsStandard', N'SortOrder') AND [object_id] = OBJECT_ID(N'[EducationLevelDefinitions]'))
    SET IDENTITY_INSERT [EducationLevelDefinitions] ON;
INSERT INTO [EducationLevelDefinitions] ([Id], [Code], [DefaultName], [IsStandard], [SortOrder])
VALUES ('10000000-0000-0000-0000-000000000001', N'INITIAL', N'Inicial', CAST(1 AS bit), 1),
('10000000-0000-0000-0000-000000000002', N'PRIMARY', N'Primaria', CAST(1 AS bit), 2),
('10000000-0000-0000-0000-000000000003', N'SECONDARY', N'Secundaria', CAST(1 AS bit), 3),
('10000000-0000-0000-0000-000000000004', N'TECHNICAL', N'Técnico', CAST(1 AS bit), 4),
('10000000-0000-0000-0000-000000000005', N'HIGHER', N'Superior', CAST(1 AS bit), 5);
IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Code', N'DefaultName', N'IsStandard', N'SortOrder') AND [object_id] = OBJECT_ID(N'[EducationLevelDefinitions]'))
    SET IDENTITY_INSERT [EducationLevelDefinitions] OFF;

CREATE INDEX [IX_CourseSections_InstitutionId_InstitutionSubjectId] ON [CourseSections] ([InstitutionId], [InstitutionSubjectId]);

CREATE UNIQUE INDEX [IX_AttendanceSessions_InstitutionId_CourseSectionId_SessionDate_StartTime] ON [AttendanceSessions] ([InstitutionId], [CourseSectionId], [SessionDate], [StartTime]);

CREATE UNIQUE INDEX [IX_Campuses_InstitutionId_Code] ON [Campuses] ([InstitutionId], [Code]);

CREATE UNIQUE INDEX [IX_EducationGrades_InstitutionId_InstitutionEducationLevelId_Code] ON [EducationGrades] ([InstitutionId], [InstitutionEducationLevelId], [Code]);

CREATE UNIQUE INDEX [IX_EducationLevelDefinitions_Code] ON [EducationLevelDefinitions] ([Code]);

CREATE INDEX [IX_EnrollmentHistories_InstitutionId_EnrollmentId] ON [EnrollmentHistories] ([InstitutionId], [EnrollmentId]);

CREATE UNIQUE INDEX [IX_Guardians_InstitutionId_Email] ON [Guardians] ([InstitutionId], [Email]);

CREATE UNIQUE INDEX [IX_InstitutionEducationLevels_InstitutionId_Code] ON [InstitutionEducationLevels] ([InstitutionId], [Code]);

CREATE INDEX [IX_InstitutionEducationLevels_StandardLevelId] ON [InstitutionEducationLevels] ([StandardLevelId]);

CREATE UNIQUE INDEX [IX_InstitutionSubjects_InstitutionId_SubjectCatalogItemId] ON [InstitutionSubjects] ([InstitutionId], [SubjectCatalogItemId]);

CREATE INDEX [IX_InstitutionSubjects_SubjectCatalogItemId] ON [InstitutionSubjects] ([SubjectCatalogItemId]);

CREATE INDEX [IX_StudentGuardians_InstitutionId_GuardianId] ON [StudentGuardians] ([InstitutionId], [GuardianId]);

CREATE UNIQUE INDEX [IX_StudentGuardians_InstitutionId_StudentId_GuardianId] ON [StudentGuardians] ([InstitutionId], [StudentId], [GuardianId]);

CREATE INDEX [IX_StudentTransfers_InstitutionId_FromCampusId] ON [StudentTransfers] ([InstitutionId], [FromCampusId]);

CREATE INDEX [IX_StudentTransfers_InstitutionId_StudentId] ON [StudentTransfers] ([InstitutionId], [StudentId]);

CREATE INDEX [IX_StudentTransfers_InstitutionId_ToCampusId] ON [StudentTransfers] ([InstitutionId], [ToCampusId]);

CREATE UNIQUE INDEX [IX_SubjectCatalogItems_Code] ON [SubjectCatalogItems] ([Code]);

CREATE INDEX [IX_SubjectCatalogRequests_InstitutionId] ON [SubjectCatalogRequests] ([InstitutionId]);

ALTER TABLE [CourseSections] ADD CONSTRAINT [FK_CourseSections_InstitutionSubjects_InstitutionId_InstitutionSubjectId] FOREIGN KEY ([InstitutionId], [InstitutionSubjectId]) REFERENCES [InstitutionSubjects] ([InstitutionId], [Id]) ON DELETE NO ACTION;

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261127205045_Stage4AcademicStructure', N'10.0.14');

COMMIT;
GO

BEGIN TRANSACTION;
ALTER TABLE [Attendances] ADD [AttendanceSessionId] uniqueidentifier NULL;

CREATE INDEX [IX_Attendances_InstitutionId_AttendanceSessionId] ON [Attendances] ([InstitutionId], [AttendanceSessionId]);

ALTER TABLE [Attendances] ADD CONSTRAINT [FK_Attendances_AttendanceSessions_InstitutionId_AttendanceSessionId] FOREIGN KEY ([InstitutionId], [AttendanceSessionId]) REFERENCES [AttendanceSessions] ([InstitutionId], [Id]) ON DELETE NO ACTION;

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261127205208_Stage4AttendanceSessions', N'10.0.14');

COMMIT;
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
