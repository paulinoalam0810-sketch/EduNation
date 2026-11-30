using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EduNation.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddInstitutionContactDetails : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                INSERT INTO [dbo].[PermissionDefinitions] ([Code], [Name], [Category], [Description])
                VALUES (N'institution.settings.manage', N'Manage institution settings', N'Institution', N'Allows editing institutional profile and contact details.');
                """);

            migrationBuilder.AddColumn<string>(
                name: "Address",
                table: "Institutions",
                type: "nvarchar(250)",
                maxLength: 250,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "City",
                table: "Institutions",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ContactEmail",
                table: "Institutions",
                type: "nvarchar(254)",
                maxLength: 254,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Country",
                table: "Institutions",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Phone",
                table: "Institutions",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Province",
                table: "Institutions",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Website",
                table: "Institutions",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DECLARE @InstitutionId uniqueidentifier;
                DECLARE institution_cursor CURSOR LOCAL FAST_FORWARD FOR
                    SELECT [Id] FROM [dbo].[Institutions];

                OPEN institution_cursor;
                FETCH NEXT FROM institution_cursor INTO @InstitutionId;
                WHILE @@FETCH_STATUS = 0
                BEGIN
                    EXEC sys.sp_set_session_context @key = N'InstitutionId', @value = @InstitutionId;
                    DELETE FROM [dbo].[InstitutionRolePermissions]
                    WHERE [InstitutionId] = @InstitutionId
                      AND [PermissionCode] = N'institution.settings.manage';
                    FETCH NEXT FROM institution_cursor INTO @InstitutionId;
                END;
                CLOSE institution_cursor;
                DEALLOCATE institution_cursor;

                EXEC sys.sp_set_session_context @key = N'InstitutionId', @value = NULL;
                DELETE FROM [dbo].[PermissionDefinitions]
                WHERE [Code] = N'institution.settings.manage';
                """);

            migrationBuilder.DropColumn(
                name: "Address",
                table: "Institutions");

            migrationBuilder.DropColumn(
                name: "City",
                table: "Institutions");

            migrationBuilder.DropColumn(
                name: "ContactEmail",
                table: "Institutions");

            migrationBuilder.DropColumn(
                name: "Country",
                table: "Institutions");

            migrationBuilder.DropColumn(
                name: "Phone",
                table: "Institutions");

            migrationBuilder.DropColumn(
                name: "Province",
                table: "Institutions");

            migrationBuilder.DropColumn(
                name: "Website",
                table: "Institutions");
        }
    }
}
