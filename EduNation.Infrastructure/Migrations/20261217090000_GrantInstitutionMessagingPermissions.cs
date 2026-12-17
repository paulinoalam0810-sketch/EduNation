using EduNation.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace EduNation.Infrastructure.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261217090000_GrantInstitutionMessagingPermissions")]
public sealed class GrantInstitutionMessagingPermissions : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            GRANT SELECT, INSERT ON OBJECT::[dbo].[InstitutionConversations] TO [edunation_app_role];
            GRANT UPDATE ([LastMessageAt]) ON OBJECT::[dbo].[InstitutionConversations] TO [edunation_app_role];
            GRANT SELECT, INSERT ON OBJECT::[dbo].[InstitutionConversationParticipants] TO [edunation_app_role];
            GRANT UPDATE ([LastReadAt]) ON OBJECT::[dbo].[InstitutionConversationParticipants] TO [edunation_app_role];
            GRANT SELECT, INSERT ON OBJECT::[dbo].[InstitutionMessages] TO [edunation_app_role];
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            REVOKE SELECT, INSERT ON OBJECT::[dbo].[InstitutionConversations] FROM [edunation_app_role];
            REVOKE UPDATE ([LastMessageAt]) ON OBJECT::[dbo].[InstitutionConversations] FROM [edunation_app_role];
            REVOKE SELECT, INSERT ON OBJECT::[dbo].[InstitutionConversationParticipants] FROM [edunation_app_role];
            REVOKE UPDATE ([LastReadAt]) ON OBJECT::[dbo].[InstitutionConversationParticipants] FROM [edunation_app_role];
            REVOKE SELECT, INSERT ON OBJECT::[dbo].[InstitutionMessages] FROM [edunation_app_role];
            """);
    }
}
