BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127184500_Stage3IdentityAuthorization'
)
BEGIN
    IF EXISTS
    (
        SELECT [NormalizedEmail]
        FROM [dbo].[AspNetUsers]
        WHERE [NormalizedEmail] IS NOT NULL
        GROUP BY [NormalizedEmail]
        HAVING COUNT_BIG(*) > 1
    )
        THROW 51001, 'Cannot enforce global email uniqueness: duplicate normalized email addresses already exist.', 1;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127184500_Stage3IdentityAuthorization'
)
BEGIN
    DROP INDEX [EmailIndex] ON [AspNetUsers];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127184500_Stage3IdentityAuthorization'
)
BEGIN
    ALTER TABLE [UserInstitutions] ADD [RevokedAt] datetimeoffset NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127184500_Stage3IdentityAuthorization'
)
BEGIN
    ALTER TABLE [UserInstitutions] ADD [Status] nvarchar(20) NOT NULL DEFAULT N'Active';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127184500_Stage3IdentityAuthorization'
)
BEGIN
    ALTER TABLE [UserInstitutions] ADD [SuspendedAt] datetimeoffset NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127184500_Stage3IdentityAuthorization'
)
BEGIN
    CREATE TABLE [InstitutionRoles] (
        [Id] uniqueidentifier NOT NULL,
        [InstitutionId] uniqueidentifier NOT NULL,
        [Name] nvarchar(80) NOT NULL,
        [NormalizedName] nvarchar(80) NOT NULL,
        [Description] nvarchar(300) NULL,
        [IsSystem] bit NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        CONSTRAINT [PK_InstitutionRoles] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_InstitutionRoles_Institutions_InstitutionId] FOREIGN KEY ([InstitutionId]) REFERENCES [Institutions] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127184500_Stage3IdentityAuthorization'
)
BEGIN
    CREATE TABLE [PermissionDefinitions] (
        [Code] nvarchar(120) NOT NULL,
        [Name] nvarchar(120) NOT NULL,
        [Category] nvarchar(80) NOT NULL,
        [Description] nvarchar(300) NULL,
        CONSTRAINT [PK_PermissionDefinitions] PRIMARY KEY ([Code])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127184500_Stage3IdentityAuthorization'
)
BEGIN
    CREATE TABLE [RefreshTokens] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] nvarchar(450) NOT NULL,
        [TokenHash] nvarchar(64) NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [ExpiresAt] datetimeoffset NOT NULL,
        [RevokedAt] datetimeoffset NULL,
        [ReplacedByTokenHash] nvarchar(64) NULL,
        [CreatedByIp] nvarchar(64) NULL,
        CONSTRAINT [PK_RefreshTokens] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_RefreshTokens_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127184500_Stage3IdentityAuthorization'
)
BEGIN
    CREATE TABLE [InstitutionInvitations] (
        [Id] uniqueidentifier NOT NULL,
        [InstitutionId] uniqueidentifier NOT NULL,
        [Email] nvarchar(256) NOT NULL,
        [TokenHash] nvarchar(64) NOT NULL,
        [InstitutionRoleId] uniqueidentifier NOT NULL,
        [InvitedByUserId] nvarchar(450) NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [ExpiresAt] datetimeoffset NOT NULL,
        [AcceptedAt] datetimeoffset NULL,
        [RevokedAt] datetimeoffset NULL,
        CONSTRAINT [PK_InstitutionInvitations] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_InstitutionInvitations_InstitutionRoles_InstitutionRoleId] FOREIGN KEY ([InstitutionRoleId]) REFERENCES [InstitutionRoles] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_InstitutionInvitations_Institutions_InstitutionId] FOREIGN KEY ([InstitutionId]) REFERENCES [Institutions] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127184500_Stage3IdentityAuthorization'
)
BEGIN
    CREATE TABLE [UserInstitutionRoles] (
        [UserId] nvarchar(450) NOT NULL,
        [InstitutionId] uniqueidentifier NOT NULL,
        [InstitutionRoleId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_UserInstitutionRoles] PRIMARY KEY ([UserId], [InstitutionId], [InstitutionRoleId]),
        CONSTRAINT [FK_UserInstitutionRoles_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_UserInstitutionRoles_InstitutionRoles_InstitutionRoleId] FOREIGN KEY ([InstitutionRoleId]) REFERENCES [InstitutionRoles] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_UserInstitutionRoles_Institutions_InstitutionId] FOREIGN KEY ([InstitutionId]) REFERENCES [Institutions] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127184500_Stage3IdentityAuthorization'
)
BEGIN
    CREATE TABLE [InstitutionRolePermissions] (
        [InstitutionRoleId] uniqueidentifier NOT NULL,
        [PermissionCode] nvarchar(120) NOT NULL,
        CONSTRAINT [PK_InstitutionRolePermissions] PRIMARY KEY ([InstitutionRoleId], [PermissionCode]),
        CONSTRAINT [FK_InstitutionRolePermissions_InstitutionRoles_InstitutionRoleId] FOREIGN KEY ([InstitutionRoleId]) REFERENCES [InstitutionRoles] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_InstitutionRolePermissions_PermissionDefinitions_PermissionCode] FOREIGN KEY ([PermissionCode]) REFERENCES [PermissionDefinitions] ([Code]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127184500_Stage3IdentityAuthorization'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [EmailIndex] ON [AspNetUsers] ([NormalizedEmail]) WHERE [NormalizedEmail] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127184500_Stage3IdentityAuthorization'
)
BEGIN
    CREATE INDEX [IX_InstitutionInvitations_InstitutionId_Email] ON [InstitutionInvitations] ([InstitutionId], [Email]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127184500_Stage3IdentityAuthorization'
)
BEGIN
    CREATE INDEX [IX_InstitutionInvitations_InstitutionRoleId] ON [InstitutionInvitations] ([InstitutionRoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127184500_Stage3IdentityAuthorization'
)
BEGIN
    CREATE UNIQUE INDEX [IX_InstitutionInvitations_TokenHash] ON [InstitutionInvitations] ([TokenHash]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127184500_Stage3IdentityAuthorization'
)
BEGIN
    CREATE INDEX [IX_InstitutionRolePermissions_PermissionCode] ON [InstitutionRolePermissions] ([PermissionCode]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127184500_Stage3IdentityAuthorization'
)
BEGIN
    CREATE UNIQUE INDEX [IX_InstitutionRoles_InstitutionId_NormalizedName] ON [InstitutionRoles] ([InstitutionId], [NormalizedName]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127184500_Stage3IdentityAuthorization'
)
BEGIN
    CREATE UNIQUE INDEX [IX_RefreshTokens_TokenHash] ON [RefreshTokens] ([TokenHash]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127184500_Stage3IdentityAuthorization'
)
BEGIN
    CREATE INDEX [IX_RefreshTokens_UserId_ExpiresAt] ON [RefreshTokens] ([UserId], [ExpiresAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127184500_Stage3IdentityAuthorization'
)
BEGIN
    CREATE INDEX [IX_UserInstitutionRoles_InstitutionId] ON [UserInstitutionRoles] ([InstitutionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127184500_Stage3IdentityAuthorization'
)
BEGIN
    CREATE INDEX [IX_UserInstitutionRoles_InstitutionRoleId] ON [UserInstitutionRoles] ([InstitutionRoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127184500_Stage3IdentityAuthorization'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261127184500_Stage3IdentityAuthorization', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127184745_EnforceInstitutionRoleTenantIntegrity'
)
BEGIN
    ALTER TABLE [InstitutionInvitations] DROP CONSTRAINT [FK_InstitutionInvitations_InstitutionRoles_InstitutionRoleId];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127184745_EnforceInstitutionRoleTenantIntegrity'
)
BEGIN
    ALTER TABLE [UserInstitutionRoles] DROP CONSTRAINT [FK_UserInstitutionRoles_InstitutionRoles_InstitutionRoleId];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127184745_EnforceInstitutionRoleTenantIntegrity'
)
BEGIN
    DROP INDEX [IX_UserInstitutionRoles_InstitutionId] ON [UserInstitutionRoles];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127184745_EnforceInstitutionRoleTenantIntegrity'
)
BEGIN
    DROP INDEX [IX_UserInstitutionRoles_InstitutionRoleId] ON [UserInstitutionRoles];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127184745_EnforceInstitutionRoleTenantIntegrity'
)
BEGIN
    DROP INDEX [IX_InstitutionInvitations_InstitutionRoleId] ON [InstitutionInvitations];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127184745_EnforceInstitutionRoleTenantIntegrity'
)
BEGIN
    ALTER TABLE [InstitutionRoles] ADD CONSTRAINT [AK_InstitutionRoles_InstitutionId_Id] UNIQUE ([InstitutionId], [Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127184745_EnforceInstitutionRoleTenantIntegrity'
)
BEGIN
    CREATE INDEX [IX_UserInstitutionRoles_InstitutionId_InstitutionRoleId] ON [UserInstitutionRoles] ([InstitutionId], [InstitutionRoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127184745_EnforceInstitutionRoleTenantIntegrity'
)
BEGIN
    CREATE INDEX [IX_InstitutionInvitations_InstitutionId_InstitutionRoleId] ON [InstitutionInvitations] ([InstitutionId], [InstitutionRoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127184745_EnforceInstitutionRoleTenantIntegrity'
)
BEGIN
    ALTER TABLE [InstitutionInvitations] ADD CONSTRAINT [FK_InstitutionInvitations_InstitutionRoles_InstitutionId_InstitutionRoleId] FOREIGN KEY ([InstitutionId], [InstitutionRoleId]) REFERENCES [InstitutionRoles] ([InstitutionId], [Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127184745_EnforceInstitutionRoleTenantIntegrity'
)
BEGIN
    ALTER TABLE [UserInstitutionRoles] ADD CONSTRAINT [FK_UserInstitutionRoles_InstitutionRoles_InstitutionId_InstitutionRoleId] FOREIGN KEY ([InstitutionId], [InstitutionRoleId]) REFERENCES [InstitutionRoles] ([InstitutionId], [Id]) ON DELETE CASCADE;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127184745_EnforceInstitutionRoleTenantIntegrity'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261127184745_EnforceInstitutionRoleTenantIntegrity', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127184912_AddInstitutionScopeToRolePermissions'
)
BEGIN
    ALTER TABLE [InstitutionRolePermissions] DROP CONSTRAINT [FK_InstitutionRolePermissions_InstitutionRoles_InstitutionRoleId];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127184912_AddInstitutionScopeToRolePermissions'
)
BEGIN
    ALTER TABLE [InstitutionRolePermissions] DROP CONSTRAINT [PK_InstitutionRolePermissions];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127184912_AddInstitutionScopeToRolePermissions'
)
BEGIN
    ALTER TABLE [InstitutionRolePermissions] ADD [InstitutionId] uniqueidentifier NOT NULL DEFAULT '00000000-0000-0000-0000-000000000000';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127184912_AddInstitutionScopeToRolePermissions'
)
BEGIN
    ALTER TABLE [InstitutionRolePermissions] ADD CONSTRAINT [PK_InstitutionRolePermissions] PRIMARY KEY ([InstitutionId], [InstitutionRoleId], [PermissionCode]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127184912_AddInstitutionScopeToRolePermissions'
)
BEGIN
    ALTER TABLE [InstitutionRolePermissions] ADD CONSTRAINT [FK_InstitutionRolePermissions_InstitutionRoles_InstitutionId_InstitutionRoleId] FOREIGN KEY ([InstitutionId], [InstitutionRoleId]) REFERENCES [InstitutionRoles] ([InstitutionId], [Id]) ON DELETE CASCADE;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127184912_AddInstitutionScopeToRolePermissions'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261127184912_AddInstitutionScopeToRolePermissions', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127184941_SeedAndSecureInstitutionAuthorization'
)
BEGIN
    INSERT INTO [dbo].[PermissionDefinitions] ([Code], [Name], [Category], [Description])
    VALUES
    (N'institution.members.read', N'View institution members', N'Institution', NULL),
    (N'institution.members.manage', N'Manage institution members', N'Institution', NULL),
    (N'roles.read', N'View roles and permissions', N'Security', NULL),
    (N'roles.manage', N'Manage roles and permissions', N'Security', NULL),
    (N'students.read', N'View students', N'Academic', N'Allows institution-wide access to student records.'),
    (N'students.manage', N'Manage students', N'Academic', NULL),
    (N'teachers.read', N'View teachers', N'Academic', NULL),
    (N'teachers.manage', N'Manage teachers', N'Academic', NULL),
    (N'courses.read', N'View courses and sections', N'Academic', NULL),
    (N'courses.manage', N'Manage courses and sections', N'Academic', NULL),
    (N'enrollments.read', N'View enrollments', N'Academic', N'Allows institution-wide access to enrollment records.'),
    (N'enrollments.manage', N'Manage enrollments', N'Academic', NULL),
    (N'attendance.read', N'View attendance', N'Academic', N'Allows institution-wide access to attendance records.'),
    (N'attendance.manage', N'Manage attendance', N'Academic', NULL),
    (N'grades.read', N'View grades', N'Academic', N'Allows institution-wide access to student grades.'),
    (N'grades.manage', N'Manage grades', N'Academic', NULL),
    (N'academic-periods.read', N'View academic periods', N'Academic', NULL),
    (N'academic-periods.manage', N'Manage academic periods', N'Academic', NULL),
    (N'audit.read', N'View audit history', N'Security', NULL);

    INSERT INTO [dbo].[InstitutionRoles]
        ([Id], [InstitutionId], [Name], [NormalizedName], [Description], [IsSystem], [IsActive], [CreatedAt])
    SELECT NEWID(), i.[Id], roleData.[Name], UPPER(roleData.[Name]), NULL, 1, 1, SYSUTCDATETIME()
    FROM [dbo].[Institutions] i
    CROSS JOIN (VALUES
        (N'Owner'), (N'Admin'), (N'Coordinator'),
        (N'Teacher'), (N'Student'), (N'Guardian')
    ) roleData([Name])
    WHERE NOT EXISTS
    (
        SELECT 1 FROM [dbo].[InstitutionRoles] existing
        WHERE existing.[InstitutionId] = i.[Id]
          AND existing.[NormalizedName] = UPPER(roleData.[Name])
    );

    INSERT INTO [dbo].[UserInstitutionRoles] ([UserId], [InstitutionId], [InstitutionRoleId])
    SELECT ui.[UserId], ui.[InstitutionId], role.[Id]
    FROM [dbo].[UserInstitutions] ui
    CROSS APPLY
    (
        SELECT CASE WHEN EXISTS
        (
            SELECT 1 FROM [dbo].[InstitutionRoles] candidate
            WHERE candidate.[InstitutionId] = ui.[InstitutionId]
              AND candidate.[NormalizedName] = UPPER(ui.[Role])
        ) THEN UPPER(ui.[Role]) ELSE N'STUDENT' END AS [RoleName]
    ) legacyRole
    INNER JOIN [dbo].[InstitutionRoles] role
        ON role.[InstitutionId] = ui.[InstitutionId]
       AND role.[NormalizedName] = legacyRole.[RoleName]
    WHERE NOT EXISTS
    (
        SELECT 1 FROM [dbo].[UserInstitutionRoles] existing
        WHERE existing.[UserId] = ui.[UserId]
          AND existing.[InstitutionId] = ui.[InstitutionId]
          AND existing.[InstitutionRoleId] = role.[Id]
    );

    INSERT INTO [dbo].[InstitutionRolePermissions]
        ([InstitutionId], [InstitutionRoleId], [PermissionCode])
    SELECT role.[InstitutionId], role.[Id], permission.[Code]
    FROM [dbo].[InstitutionRoles] role
    CROSS JOIN [dbo].[PermissionDefinitions] permission
    WHERE
    (
        role.[NormalizedName] IN (N'OWNER', N'ADMIN')
        OR (role.[NormalizedName] = N'COORDINATOR' AND permission.[Code] IN
            (N'students.read', N'teachers.read', N'courses.read', N'enrollments.read',
             N'attendance.read', N'attendance.manage', N'grades.read', N'academic-periods.read'))
        OR (role.[NormalizedName] = N'TEACHER' AND permission.[Code] IN
            (N'courses.read'))
    )
    AND NOT EXISTS
    (
        SELECT 1 FROM [dbo].[InstitutionRolePermissions] existing
        WHERE existing.[InstitutionId] = role.[InstitutionId]
          AND existing.[InstitutionRoleId] = role.[Id]
          AND existing.[PermissionCode] = permission.[Code]
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127184941_SeedAndSecureInstitutionAuthorization'
)
BEGIN
    ALTER SECURITY POLICY [Security].[TenantIsolationPolicy]
        ADD FILTER PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionRoles],
        ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionRoles] AFTER INSERT,
        ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionRoles] AFTER UPDATE,
        ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionRoles] BEFORE UPDATE,
        ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionRoles] BEFORE DELETE,

        ADD FILTER PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionInvitations],
        ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionInvitations] AFTER INSERT,
        ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionInvitations] AFTER UPDATE,
        ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionInvitations] BEFORE UPDATE,
        ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionInvitations] BEFORE DELETE,

        ADD FILTER PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[UserInstitutionRoles],
        ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[UserInstitutionRoles] AFTER INSERT,
        ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[UserInstitutionRoles] AFTER UPDATE,
        ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[UserInstitutionRoles] BEFORE UPDATE,
        ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[UserInstitutionRoles] BEFORE DELETE,

        ADD FILTER PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionRolePermissions],
        ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionRolePermissions] AFTER INSERT,
        ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionRolePermissions] AFTER UPDATE,
        ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionRolePermissions] BEFORE UPDATE,
        ADD BLOCK PREDICATE [Security].[fn_TenantInstitutionPredicate]([InstitutionId]) ON [dbo].[InstitutionRolePermissions] BEFORE DELETE;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127184941_SeedAndSecureInstitutionAuthorization'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261127184941_SeedAndSecureInstitutionAuthorization', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127191420_AddSuperAdminScopedAccess'
)
BEGIN
    CREATE TABLE [SuperAdminAccessGrants] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] nvarchar(450) NOT NULL,
        [InstitutionId] uniqueidentifier NOT NULL,
        [Reason] nvarchar(500) NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [ExpiresAt] datetimeoffset NOT NULL,
        [RevokedAt] datetimeoffset NULL,
        CONSTRAINT [PK_SuperAdminAccessGrants] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_SuperAdminAccessGrants_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_SuperAdminAccessGrants_Institutions_InstitutionId] FOREIGN KEY ([InstitutionId]) REFERENCES [Institutions] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127191420_AddSuperAdminScopedAccess'
)
BEGIN
    CREATE TABLE [SuperAdminAuditLogs] (
        [Id] uniqueidentifier NOT NULL,
        [ActorUserId] nvarchar(450) NOT NULL,
        [InstitutionId] uniqueidentifier NULL,
        [Action] nvarchar(100) NOT NULL,
        [Reason] nvarchar(500) NOT NULL,
        [TargetUserId] nvarchar(450) NULL,
        [Metadata] nvarchar(4000) NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        CONSTRAINT [PK_SuperAdminAuditLogs] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127191420_AddSuperAdminScopedAccess'
)
BEGIN
    CREATE INDEX [IX_SuperAdminAccessGrants_InstitutionId] ON [SuperAdminAccessGrants] ([InstitutionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127191420_AddSuperAdminScopedAccess'
)
BEGIN
    CREATE INDEX [IX_SuperAdminAccessGrants_UserId_InstitutionId_ExpiresAt] ON [SuperAdminAccessGrants] ([UserId], [InstitutionId], [ExpiresAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127191420_AddSuperAdminScopedAccess'
)
BEGIN
    CREATE INDEX [IX_SuperAdminAuditLogs_ActorUserId_CreatedAt] ON [SuperAdminAuditLogs] ([ActorUserId], [CreatedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127191420_AddSuperAdminScopedAccess'
)
BEGIN
    CREATE INDEX [IX_SuperAdminAuditLogs_InstitutionId_CreatedAt] ON [SuperAdminAuditLogs] ([InstitutionId], [CreatedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127191420_AddSuperAdminScopedAccess'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261127191420_AddSuperAdminScopedAccess', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127191833_LinkInvitationCreatorToIdentity'
)
BEGIN
    CREATE INDEX [IX_InstitutionInvitations_InvitedByUserId] ON [InstitutionInvitations] ([InvitedByUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127191833_LinkInvitationCreatorToIdentity'
)
BEGIN
    ALTER TABLE [InstitutionInvitations] ADD CONSTRAINT [FK_InstitutionInvitations_AspNetUsers_InvitedByUserId] FOREIGN KEY ([InvitedByUserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127191833_LinkInvitationCreatorToIdentity'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261127191833_LinkInvitationCreatorToIdentity', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127195850_EnforceSingleActiveSuperAdminGrant'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_SuperAdminAccessGrants_UserId] ON [SuperAdminAccessGrants] ([UserId]) WHERE [RevokedAt] IS NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127195850_EnforceSingleActiveSuperAdminGrant'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261127195850_EnforceSingleActiveSuperAdminGrant', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127200844_Stage3IdentityIntegrityHardening'
)
BEGIN
    ALTER TABLE [UserInstitutionRoles] DROP CONSTRAINT [FK_UserInstitutionRoles_AspNetUsers_UserId];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127200844_Stage3IdentityIntegrityHardening'
)
BEGIN
    ALTER TABLE [UserInstitutionRoles] ADD CONSTRAINT [FK_UserInstitutionRoles_UserInstitutions_UserId_InstitutionId] FOREIGN KEY ([UserId], [InstitutionId]) REFERENCES [UserInstitutions] ([UserId], [InstitutionId]) ON DELETE CASCADE;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127200844_Stage3IdentityIntegrityHardening'
)
BEGIN
    ALTER TABLE [UserInstitutions] ADD CONSTRAINT [FK_UserInstitutions_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127200844_Stage3IdentityIntegrityHardening'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261127200844_Stage3IdentityIntegrityHardening', N'10.0.14');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127200859_Stage3ModelAlignment'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261127200859_Stage3ModelAlignment', N'10.0.14');
END;

COMMIT;
GO
