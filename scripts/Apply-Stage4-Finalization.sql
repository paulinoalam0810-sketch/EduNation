BEGIN TRANSACTION;
SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;
-- The migration runs in a transaction with application traffic paused.
-- Disable tenant RLS only for the controlled backfill, then restore it before commit.
ALTER SECURITY POLICY [Security].[TenantIsolationPolicy] WITH (STATE = OFF);

INSERT INTO dbo.SubjectCatalogItems (Id, Code, Name, Description, IsActive)
SELECT NEWID(), LEFT('LEGACY-' + REPLACE(CONVERT(varchar(36), course.Id), '-', ''), 32),
       course.Name, course.Description, 1
FROM dbo.Courses AS course
WHERE EXISTS (SELECT 1 FROM dbo.CourseSections section
              WHERE section.InstitutionId = course.InstitutionId
                AND section.CourseId = course.Id
                AND section.InstitutionSubjectId IS NULL)
  AND NOT EXISTS (SELECT 1 FROM dbo.SubjectCatalogItems catalog
                  WHERE catalog.Code = LEFT('LEGACY-' + REPLACE(CONVERT(varchar(36), course.Id), '-', ''), 32));

INSERT INTO dbo.InstitutionSubjects (Id, InstitutionId, SubjectCatalogItemId, DisplayName, IsEnabled)
SELECT NEWID(), course.InstitutionId, catalog.Id, course.Name, 1
FROM dbo.Courses AS course
INNER JOIN dbo.SubjectCatalogItems AS catalog
    ON catalog.Code = LEFT('LEGACY-' + REPLACE(CONVERT(varchar(36), course.Id), '-', ''), 32)
WHERE EXISTS (SELECT 1 FROM dbo.CourseSections section
              WHERE section.InstitutionId = course.InstitutionId
                AND section.CourseId = course.Id
                AND section.InstitutionSubjectId IS NULL)
  AND NOT EXISTS (SELECT 1 FROM dbo.InstitutionSubjects subject
                  WHERE subject.InstitutionId = course.InstitutionId
                    AND subject.SubjectCatalogItemId = catalog.Id);

UPDATE section
SET InstitutionSubjectId = subject.Id
FROM dbo.CourseSections AS section
INNER JOIN dbo.Courses AS course
    ON course.InstitutionId = section.InstitutionId AND course.Id = section.CourseId
INNER JOIN dbo.SubjectCatalogItems AS catalog
    ON catalog.Code = LEFT('LEGACY-' + REPLACE(CONVERT(varchar(36), course.Id), '-', ''), 32)
INNER JOIN dbo.InstitutionSubjects AS subject
    ON subject.InstitutionId = section.InstitutionId
   AND subject.SubjectCatalogItemId = catalog.Id
WHERE section.InstitutionSubjectId IS NULL;

IF EXISTS (SELECT 1 FROM dbo.CourseSections WHERE InstitutionSubjectId IS NULL)
    THROW 51000, 'Could not safely assign an institutional subject to every existing course section.', 1;

IF EXISTS (
    SELECT 1 FROM dbo.InstitutionEducationLevels
    WHERE StandardLevelId IS NOT NULL
    GROUP BY InstitutionId, StandardLevelId
    HAVING COUNT(*) > 1)
    THROW 51001, 'Duplicate standard education levels exist for an institution. Resolve them before applying this migration.', 1;

ALTER SECURITY POLICY [Security].[TenantIsolationPolicy] WITH (STATE = ON);

DROP INDEX [IX_CourseSections_InstitutionId_InstitutionSubjectId] ON [CourseSections];
DECLARE @var nvarchar(max);
SELECT @var = QUOTENAME([d].[name])
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[CourseSections]') AND [c].[name] = N'InstitutionSubjectId');
IF @var IS NOT NULL EXEC(N'ALTER TABLE [CourseSections] DROP CONSTRAINT ' + @var + ';');
ALTER TABLE [CourseSections] ALTER COLUMN [InstitutionSubjectId] uniqueidentifier NOT NULL;
CREATE INDEX [IX_CourseSections_InstitutionId_InstitutionSubjectId] ON [CourseSections] ([InstitutionId], [InstitutionSubjectId]);

CREATE UNIQUE INDEX [IX_InstitutionEducationLevels_InstitutionId_StandardLevelId] ON [InstitutionEducationLevels] ([InstitutionId], [StandardLevelId]) WHERE [StandardLevelId] IS NOT NULL;

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261127214239_Stage4InstitutionSubjectIntegrity', N'10.0.14');

COMMIT;
GO
