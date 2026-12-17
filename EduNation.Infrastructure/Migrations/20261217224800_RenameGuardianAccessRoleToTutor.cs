using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EduNation.Infrastructure.Migrations
{
    public partial class RenameGuardianAccessRoleToTutor : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF OBJECT_ID(N'[Security].[TenantIsolationPolicy]', N'SP') IS NOT NULL
                    ALTER SECURITY POLICY [Security].[TenantIsolationPolicy] WITH (STATE = OFF);

                DECLARE @InstitutionId uniqueidentifier;
                DECLARE @GuardianRoleId uniqueidentifier;
                DECLARE @TutorRoleId uniqueidentifier;

                DECLARE institution_cursor CURSOR LOCAL FAST_FORWARD FOR
                    SELECT DISTINCT [InstitutionId]
                    FROM [dbo].[InstitutionRoles]
                    WHERE [NormalizedName] = N'GUARDIAN' AND [IsSystem] = 1;

                OPEN institution_cursor;
                FETCH NEXT FROM institution_cursor INTO @InstitutionId;

                WHILE @@FETCH_STATUS = 0
                BEGIN
                    SELECT @GuardianRoleId = [Id]
                    FROM [dbo].[InstitutionRoles]
                    WHERE [InstitutionId] = @InstitutionId
                      AND [NormalizedName] = N'GUARDIAN'
                      AND [IsSystem] = 1;

                    SELECT @TutorRoleId = [Id]
                    FROM [dbo].[InstitutionRoles]
                    WHERE [InstitutionId] = @InstitutionId
                      AND [NormalizedName] = N'TUTOR'
                      AND [IsSystem] = 1;

                    IF @GuardianRoleId IS NOT NULL AND @TutorRoleId IS NOT NULL
                    BEGIN
                        INSERT INTO [dbo].[InstitutionRolePermissions]
                            ([InstitutionId], [InstitutionRoleId], [PermissionCode])
                        SELECT source.[InstitutionId], @TutorRoleId, source.[PermissionCode]
                        FROM [dbo].[InstitutionRolePermissions] source
                        WHERE source.[InstitutionId] = @InstitutionId
                          AND source.[InstitutionRoleId] = @GuardianRoleId
                          AND NOT EXISTS
                          (
                              SELECT 1 FROM [dbo].[InstitutionRolePermissions] target
                              WHERE target.[InstitutionId] = source.[InstitutionId]
                                AND target.[InstitutionRoleId] = @TutorRoleId
                                AND target.[PermissionCode] = source.[PermissionCode]
                          );

                        DELETE oldAssignment
                        FROM [dbo].[UserInstitutionRoles] oldAssignment
                        WHERE oldAssignment.[InstitutionId] = @InstitutionId
                          AND oldAssignment.[InstitutionRoleId] = @GuardianRoleId
                          AND EXISTS
                          (
                              SELECT 1 FROM [dbo].[UserInstitutionRoles] newAssignment
                              WHERE newAssignment.[UserId] = oldAssignment.[UserId]
                                AND newAssignment.[InstitutionId] = oldAssignment.[InstitutionId]
                                AND newAssignment.[InstitutionRoleId] = @TutorRoleId
                          );

                        UPDATE [dbo].[UserInstitutionRoles]
                        SET [InstitutionRoleId] = @TutorRoleId
                        WHERE [InstitutionId] = @InstitutionId
                          AND [InstitutionRoleId] = @GuardianRoleId;

                        DELETE FROM [dbo].[InstitutionRolePermissions]
                        WHERE [InstitutionId] = @InstitutionId
                          AND [InstitutionRoleId] = @GuardianRoleId;

                        DELETE FROM [dbo].[InstitutionRoles]
                        WHERE [InstitutionId] = @InstitutionId AND [Id] = @GuardianRoleId;
                    END
                    ELSE IF @GuardianRoleId IS NOT NULL
                    BEGIN
                        UPDATE [dbo].[InstitutionRoles]
                        SET [Name] = N'Tutor', [NormalizedName] = N'TUTOR',
                            [Description] = N'Acceso institucional de tutor o responsable.'
                        WHERE [InstitutionId] = @InstitutionId AND [Id] = @GuardianRoleId;
                    END;

                    UPDATE [dbo].[UserInstitutions]
                    SET [Role] = N'Tutor', [AccountType] = N'Tutor'
                    WHERE [InstitutionId] = @InstitutionId
                      AND ([Role] IN (N'Guardian', N'Parent') OR [AccountType] IN (N'Guardian', N'Parent'));

                    SET @GuardianRoleId = NULL;
                    SET @TutorRoleId = NULL;
                    FETCH NEXT FROM institution_cursor INTO @InstitutionId;
                END;

                CLOSE institution_cursor;
                DEALLOCATE institution_cursor;

                UPDATE [dbo].[UserInstitutions]
                SET [Role] = N'Tutor', [AccountType] = N'Tutor'
                WHERE [Role] IN (N'Guardian', N'Parent') OR [AccountType] IN (N'Guardian', N'Parent');

                IF OBJECT_ID(N'[Security].[TenantIsolationPolicy]', N'SP') IS NOT NULL
                    ALTER SECURITY POLICY [Security].[TenantIsolationPolicy] WITH (STATE = ON);
                """);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF OBJECT_ID(N'[Security].[TenantIsolationPolicy]', N'SP') IS NOT NULL
                    ALTER SECURITY POLICY [Security].[TenantIsolationPolicy] WITH (STATE = OFF);

                UPDATE [dbo].[InstitutionRoles]
                SET [Name] = N'Guardian', [NormalizedName] = N'GUARDIAN',
                    [Description] = N'Institutional guardian access.'
                WHERE [NormalizedName] = N'TUTOR' AND [IsSystem] = 1;

                UPDATE [dbo].[UserInstitutions]
                SET [Role] = N'Guardian', [AccountType] = N'Guardian'
                WHERE [Role] = N'Tutor' OR [AccountType] = N'Tutor';

                IF OBJECT_ID(N'[Security].[TenantIsolationPolicy]', N'SP') IS NOT NULL
                    ALTER SECURITY POLICY [Security].[TenantIsolationPolicy] WITH (STATE = ON);
                """);
        }
    }
}
