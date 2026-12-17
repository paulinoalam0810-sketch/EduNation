using Microsoft.Data.SqlClient;
using Xunit;

namespace EduNation.Application.Tests.Integration;

[Collection("SQL Server integration")]
public sealed class SqlServerApplicationPrincipalTests
{
    private const string ConnectionStringEnvironmentVariable = "EDUNATION_SQLSERVER_APP_TEST_CONNECTION";

    private static async Task AssumeApplicationPrincipalAsync(SqlConnection connection)
    {
        if (connection is SqlConnection sqlConnection
            && !new SqlConnectionStringBuilder(sqlConnection.ConnectionString).IntegratedSecurity)
        {
            return;
        }

        await using var command = connection.CreateCommand();
        command.CommandText = "EXECUTE AS LOGIN = N'edunation_app';";
        await command.ExecuteNonQueryAsync();
    }
    [SqlServerApplicationPrincipalFact]
    public async Task ApplicationPrincipal_ShouldHaveOnlyRuntimeDataPermissions()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionStringEnvironmentVariable);
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return;
        }

        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await AssumeApplicationPrincipalAsync(connection);

        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT
                SUSER_SNAME(),
                USER_NAME(),
                IS_SRVROLEMEMBER('sysadmin'),
                IS_ROLEMEMBER('db_owner'),
                IS_ROLEMEMBER('edunation_app_role'),
                HAS_PERMS_BY_NAME('dbo.Students', 'OBJECT', 'SELECT'),
                HAS_PERMS_BY_NAME('dbo.Students', 'OBJECT', 'INSERT'),
                HAS_PERMS_BY_NAME('dbo.Students', 'OBJECT', 'UPDATE'),
                HAS_PERMS_BY_NAME('dbo.Students', 'OBJECT', 'DELETE'),
                HAS_PERMS_BY_NAME('dbo.Students', 'OBJECT', 'ALTER'),
                HAS_PERMS_BY_NAME('dbo.__EFMigrationsHistory', 'OBJECT', 'SELECT'),
                HAS_PERMS_BY_NAME('dbo.InstitutionRoles', 'OBJECT', 'SELECT'),
                HAS_PERMS_BY_NAME('dbo.InstitutionInvitations', 'OBJECT', 'INSERT'),
                HAS_PERMS_BY_NAME('dbo.PermissionDefinitions', 'OBJECT', 'INSERT'),
                HAS_PERMS_BY_NAME('dbo.SuperAdminAccessGrants', 'OBJECT', 'UPDATE'),
                HAS_PERMS_BY_NAME('dbo.SuperAdminAuditLogs', 'OBJECT', 'SELECT'),
                HAS_PERMS_BY_NAME('dbo.SuperAdminAuditLogs', 'OBJECT', 'INSERT'),
                HAS_PERMS_BY_NAME('dbo.SuperAdminAuditLogs', 'OBJECT', 'UPDATE'),
                HAS_PERMS_BY_NAME('dbo.SuperAdminAuditLogs', 'OBJECT', 'DELETE'),
                HAS_PERMS_BY_NAME('dbo.Campuses', 'OBJECT', 'SELECT'),
                HAS_PERMS_BY_NAME('dbo.Campuses', 'OBJECT', 'INSERT'),
                HAS_PERMS_BY_NAME('dbo.AttendanceSessions', 'OBJECT', 'INSERT'),
                HAS_PERMS_BY_NAME('dbo.EnrollmentHistories', 'OBJECT', 'INSERT'),
                HAS_PERMS_BY_NAME('dbo.EnrollmentHistories', 'OBJECT', 'UPDATE'),
                HAS_PERMS_BY_NAME('dbo.AuditLogs', 'OBJECT', 'SELECT'),
                HAS_PERMS_BY_NAME('dbo.AuditLogs', 'OBJECT', 'INSERT'),
                HAS_PERMS_BY_NAME('dbo.AuditLogs', 'OBJECT', 'UPDATE'),
                HAS_PERMS_BY_NAME('dbo.AuditLogs', 'OBJECT', 'DELETE'),
                HAS_PERMS_BY_NAME('dbo.SubjectCatalogItems', 'OBJECT', 'INSERT'),
                HAS_PERMS_BY_NAME('dbo.SubjectCatalogItems', 'OBJECT', 'UPDATE'),
                HAS_PERMS_BY_NAME('dbo.InstitutionSubjects', 'OBJECT', 'UPDATE'),
                HAS_PERMS_BY_NAME('dbo.SubjectCatalogRequests', 'OBJECT', 'UPDATE'),
                HAS_PERMS_BY_NAME('dbo.StudentTransfers', 'OBJECT', 'INSERT'),
                HAS_PERMS_BY_NAME('dbo.StudentTransfers', 'OBJECT', 'UPDATE'),
                HAS_PERMS_BY_NAME('dbo.StudentGuardians', 'OBJECT', 'UPDATE'),
                HAS_PERMS_BY_NAME('dbo.AspNetRoles', 'OBJECT', 'INSERT'),
                HAS_PERMS_BY_NAME('dbo.AspNetRoles', 'OBJECT', 'UPDATE'),
                HAS_PERMS_BY_NAME('dbo.AspNetUserRoles', 'OBJECT', 'INSERT'),
                HAS_PERMS_BY_NAME('dbo.AspNetUserRoles', 'OBJECT', 'DELETE'),
                HAS_PERMS_BY_NAME('Security.AssignSuperAdminRole', 'OBJECT', 'EXECUTE'),
                HAS_PERMS_BY_NAME('dbo.AuditLogs', 'OBJECT', 'UPDATE'),
                HAS_PERMS_BY_NAME('dbo.AuditLogs', 'OBJECT', 'DELETE'),
                HAS_PERMS_BY_NAME('dbo.EnrollmentHistories', 'OBJECT', 'DELETE'),
                HAS_PERMS_BY_NAME('dbo.StudentTransfers', 'OBJECT', 'DELETE'),
                HAS_PERMS_BY_NAME('dbo.Institutions', 'OBJECT', 'DELETE'),
                HAS_PERMS_BY_NAME('dbo.UserInstitutions', 'OBJECT', 'DELETE'),
                HAS_PERMS_BY_NAME('dbo.InstitutionInvitations', 'OBJECT', 'DELETE'),
                HAS_PERMS_BY_NAME('dbo.InstitutionRoles', 'OBJECT', 'DELETE'),
                HAS_PERMS_BY_NAME('dbo.SuperAdminAccessGrants', 'OBJECT', 'DELETE'),
                HAS_PERMS_BY_NAME('dbo.RefreshTokens', 'OBJECT', 'DELETE'),
                HAS_PERMS_BY_NAME('dbo.AspNetUsers', 'OBJECT', 'DELETE'),
                HAS_PERMS_BY_NAME('dbo.AuditLogs', 'OBJECT', 'SELECT'),
                HAS_PERMS_BY_NAME('dbo.AuditLogs', 'OBJECT', 'INSERT'),
                HAS_PERMS_BY_NAME('dbo.EnrollmentHistories', 'OBJECT', 'SELECT'),
                HAS_PERMS_BY_NAME('dbo.EnrollmentHistories', 'OBJECT', 'INSERT'),
                HAS_PERMS_BY_NAME('dbo.StudentTransfers', 'OBJECT', 'SELECT'),
                HAS_PERMS_BY_NAME('dbo.StudentTransfers', 'OBJECT', 'INSERT'),
                HAS_PERMS_BY_NAME('dbo.SubjectCatalogItems', 'OBJECT', 'SELECT'),
                HAS_PERMS_BY_NAME('dbo.SubjectCatalogItems', 'OBJECT', 'INSERT'),
                HAS_PERMS_BY_NAME('dbo.EmailOutboxMessages', 'OBJECT', 'SELECT'),
                HAS_PERMS_BY_NAME('dbo.EmailOutboxMessages', 'OBJECT', 'INSERT'),
                HAS_PERMS_BY_NAME('dbo.EmailOutboxMessages', 'OBJECT', 'UPDATE'),
                HAS_PERMS_BY_NAME('dbo.EmailOutboxMessages', 'OBJECT', 'DELETE'),
                HAS_PERMS_BY_NAME('dbo.EmailOutboxMessages', 'OBJECT', 'ALTER'),
                HAS_PERMS_BY_NAME('dbo.FeeConcepts', 'OBJECT', 'SELECT'),
                HAS_PERMS_BY_NAME('dbo.FeeConcepts', 'OBJECT', 'INSERT'),
                HAS_PERMS_BY_NAME('dbo.FeeConcepts', 'OBJECT', 'UPDATE'),
                HAS_PERMS_BY_NAME('dbo.FeeConcepts', 'OBJECT', 'DELETE'),
                HAS_PERMS_BY_NAME('dbo.FeeConcepts', 'OBJECT', 'ALTER'),
                HAS_PERMS_BY_NAME('dbo.InstitutionFinanceSettings', 'OBJECT', 'SELECT'),
                HAS_PERMS_BY_NAME('dbo.InstitutionFinanceSettings', 'OBJECT', 'INSERT'),
                HAS_PERMS_BY_NAME('dbo.InstitutionFinanceSettings', 'OBJECT', 'UPDATE'),
                HAS_PERMS_BY_NAME('dbo.InstitutionFinanceSettings', 'OBJECT', 'DELETE'),
                HAS_PERMS_BY_NAME('dbo.InstitutionFinanceSettings', 'OBJECT', 'ALTER'),
                HAS_PERMS_BY_NAME('dbo.StudentCharges', 'OBJECT', 'SELECT'),
                HAS_PERMS_BY_NAME('dbo.StudentCharges', 'OBJECT', 'INSERT'),
                HAS_PERMS_BY_NAME('dbo.StudentCharges', 'OBJECT', 'UPDATE'),
                HAS_PERMS_BY_NAME('dbo.StudentCharges', 'OBJECT', 'DELETE'),
                HAS_PERMS_BY_NAME('dbo.StudentCharges', 'OBJECT', 'ALTER'),
                HAS_PERMS_BY_NAME('dbo.StudentChargeAdjustments', 'OBJECT', 'SELECT'),
                HAS_PERMS_BY_NAME('dbo.StudentChargeAdjustments', 'OBJECT', 'INSERT'),
                HAS_PERMS_BY_NAME('dbo.StudentChargeAdjustments', 'OBJECT', 'UPDATE'),
                HAS_PERMS_BY_NAME('dbo.StudentChargeAdjustments', 'OBJECT', 'DELETE'),
                HAS_PERMS_BY_NAME('dbo.StudentChargeAdjustments', 'OBJECT', 'ALTER'),
                HAS_PERMS_BY_NAME('dbo.StudentPayments', 'OBJECT', 'SELECT'),
                HAS_PERMS_BY_NAME('dbo.StudentPayments', 'OBJECT', 'INSERT'),
                HAS_PERMS_BY_NAME('dbo.StudentPayments', 'OBJECT', 'UPDATE'),
                HAS_PERMS_BY_NAME('dbo.StudentPayments', 'OBJECT', 'DELETE'),
                HAS_PERMS_BY_NAME('dbo.StudentPayments', 'OBJECT', 'ALTER'),
                HAS_PERMS_BY_NAME('dbo.PaymentAllocations', 'OBJECT', 'SELECT'),
                HAS_PERMS_BY_NAME('dbo.PaymentAllocations', 'OBJECT', 'INSERT'),
                HAS_PERMS_BY_NAME('dbo.PaymentAllocations', 'OBJECT', 'UPDATE'),
                HAS_PERMS_BY_NAME('dbo.PaymentAllocations', 'OBJECT', 'DELETE'),
                HAS_PERMS_BY_NAME('dbo.PaymentAllocations', 'OBJECT', 'ALTER'),
                HAS_PERMS_BY_NAME('dbo.CourseSchedules', 'OBJECT', 'SELECT'),
                HAS_PERMS_BY_NAME('dbo.CourseSchedules', 'OBJECT', 'INSERT'),
                HAS_PERMS_BY_NAME('dbo.CourseSchedules', 'OBJECT', 'UPDATE'),
                HAS_PERMS_BY_NAME('dbo.CourseSchedules', 'OBJECT', 'DELETE'),
                HAS_PERMS_BY_NAME('dbo.CourseSchedules', 'OBJECT', 'ALTER'),
                HAS_PERMS_BY_NAME('dbo.InstitutionNotifications', 'OBJECT', 'SELECT'),
                HAS_PERMS_BY_NAME('dbo.InstitutionNotifications', 'OBJECT', 'INSERT'),
                HAS_PERMS_BY_NAME('dbo.InstitutionNotifications', 'OBJECT', 'UPDATE'),
                HAS_PERMS_BY_NAME('dbo.InstitutionNotifications', 'OBJECT', 'DELETE'),
                HAS_PERMS_BY_NAME('dbo.InstitutionNotifications', 'OBJECT', 'ALTER'),
                HAS_PERMS_BY_NAME('dbo.InstitutionDocuments', 'OBJECT', 'SELECT'),
                HAS_PERMS_BY_NAME('dbo.InstitutionDocuments', 'OBJECT', 'INSERT'),
                HAS_PERMS_BY_NAME('dbo.InstitutionDocuments', 'OBJECT', 'UPDATE'),
                HAS_PERMS_BY_NAME('dbo.InstitutionDocuments', 'OBJECT', 'DELETE'),
                HAS_PERMS_BY_NAME('dbo.InstitutionDocuments', 'OBJECT', 'ALTER'),
                HAS_PERMS_BY_NAME('dbo.InstitutionDocuments', 'OBJECT', 'UPDATE', 'DeletedAt', 'COLUMN'),
                HAS_PERMS_BY_NAME('dbo.InstitutionDocuments', 'OBJECT', 'UPDATE', 'DeletedByUserId', 'COLUMN'),
                HAS_PERMS_BY_NAME('dbo.InstitutionDocuments', 'OBJECT', 'UPDATE', 'StorageKey', 'COLUMN'),
                HAS_PERMS_BY_NAME('dbo.InstitutionDocumentAccessLogs', 'OBJECT', 'SELECT'),
                HAS_PERMS_BY_NAME('dbo.InstitutionDocumentAccessLogs', 'OBJECT', 'INSERT'),
                HAS_PERMS_BY_NAME('dbo.InstitutionDocumentAccessLogs', 'OBJECT', 'UPDATE'),
                HAS_PERMS_BY_NAME('dbo.InstitutionDocumentAccessLogs', 'OBJECT', 'DELETE'),
                HAS_PERMS_BY_NAME('dbo.InstitutionDocumentAccessLogs', 'OBJECT', 'ALTER'),
                HAS_PERMS_BY_NAME('dbo.PrivacyRequests', 'OBJECT', 'SELECT'),
                HAS_PERMS_BY_NAME('dbo.PrivacyRequests', 'OBJECT', 'INSERT'),
                HAS_PERMS_BY_NAME('dbo.PrivacyRequests', 'OBJECT', 'UPDATE'),
                HAS_PERMS_BY_NAME('dbo.PrivacyRequests', 'OBJECT', 'DELETE'),
                HAS_PERMS_BY_NAME('dbo.PrivacyRequests', 'OBJECT', 'ALTER'),
                HAS_PERMS_BY_NAME('dbo.PrivacyRequests', 'OBJECT', 'UPDATE', 'Status', 'COLUMN'),
                HAS_PERMS_BY_NAME('dbo.PrivacyRequests', 'OBJECT', 'UPDATE', 'Description', 'COLUMN'),
                HAS_PERMS_BY_NAME('dbo.InstitutionDataRetentionPolicies', 'OBJECT', 'SELECT'),
                HAS_PERMS_BY_NAME('dbo.InstitutionDataRetentionPolicies', 'OBJECT', 'INSERT'),
                HAS_PERMS_BY_NAME('dbo.InstitutionDataRetentionPolicies', 'OBJECT', 'UPDATE'),
                HAS_PERMS_BY_NAME('dbo.InstitutionDataRetentionPolicies', 'OBJECT', 'DELETE'),
                HAS_PERMS_BY_NAME('dbo.InstitutionDataRetentionPolicies', 'OBJECT', 'ALTER');
            """;

        await using var reader = await command.ExecuteReaderAsync();
        Assert.True(await reader.ReadAsync());

        Assert.Equal("edunation_app", reader.GetString(0));
        Assert.Equal("edunation_app", reader.GetString(1));
        Assert.Equal(0, reader.GetInt32(2));
        Assert.Equal(0, reader.GetInt32(3));
        Assert.Equal(1, reader.GetInt32(4));
        Assert.Equal(1, reader.GetInt32(5));
        Assert.Equal(1, reader.GetInt32(6));
        Assert.Equal(1, reader.GetInt32(7));
        Assert.Equal(0, reader.GetInt32(8));
        Assert.Equal(0, reader.GetInt32(9));
        Assert.True(reader.IsDBNull(10) || reader.GetInt32(10) == 0);
        Assert.Equal(1, reader.GetInt32(11));
        Assert.Equal(1, reader.GetInt32(12));
        Assert.True(reader.IsDBNull(13) || reader.GetInt32(13) == 0);
        Assert.Equal(1, reader.GetInt32(14));
        Assert.Equal(1, reader.GetInt32(15));
        Assert.Equal(1, reader.GetInt32(16));
        Assert.True(reader.IsDBNull(17) || reader.GetInt32(17) == 0);
        Assert.True(reader.IsDBNull(18) || reader.GetInt32(18) == 0);
        Assert.Equal(1, reader.GetInt32(19));
        Assert.Equal(1, reader.GetInt32(20));
        Assert.Equal(1, reader.GetInt32(21));
        Assert.Equal(1, reader.GetInt32(22));
        Assert.True(reader.IsDBNull(23) || reader.GetInt32(23) == 0);
        Assert.Equal(1, reader.GetInt32(24));
        Assert.Equal(1, reader.GetInt32(25));
        Assert.True(reader.IsDBNull(26) || reader.GetInt32(26) == 0);
        Assert.True(reader.IsDBNull(27) || reader.GetInt32(27) == 0);
        Assert.True(reader.IsDBNull(28) || reader.GetInt32(28) == 0);
        Assert.True(reader.IsDBNull(29) || reader.GetInt32(29) == 0);
        Assert.Equal(1, reader.GetInt32(30));
        Assert.Equal(1, reader.GetInt32(31));
        Assert.Equal(1, reader.GetInt32(32));
        Assert.True(reader.IsDBNull(33) || reader.GetInt32(33) == 0);
        Assert.Equal(1, reader.GetInt32(34));
        Assert.True(reader.IsDBNull(35) || reader.GetInt32(35) == 0);
        Assert.True(reader.IsDBNull(36) || reader.GetInt32(36) == 0);
        Assert.True(reader.IsDBNull(37) || reader.GetInt32(37) == 0);
        Assert.True(reader.IsDBNull(38) || reader.GetInt32(38) == 0);
        Assert.Equal(1, reader.GetInt32(39));
        for (var ordinal = 40; ordinal <= 50; ordinal++)
            Assert.True(reader.IsDBNull(ordinal) || reader.GetInt32(ordinal) == 0);
        Assert.Equal(1, reader.GetInt32(51));
        Assert.Equal(1, reader.GetInt32(52));
        Assert.Equal(1, reader.GetInt32(53));
        Assert.Equal(1, reader.GetInt32(54));
        Assert.Equal(1, reader.GetInt32(55));
        Assert.Equal(1, reader.GetInt32(56));
        Assert.Equal(1, reader.GetInt32(57));
        Assert.True(reader.IsDBNull(58) || reader.GetInt32(58) == 0);
        Assert.Equal(1, reader.GetInt32(59));
        Assert.Equal(1, reader.GetInt32(60));
        Assert.Equal(1, reader.GetInt32(61));
        Assert.Equal(1, reader.GetInt32(62));
        Assert.True(reader.IsDBNull(63) || reader.GetInt32(63) == 0);
        foreach (var ordinal in new[] { 64, 65, 66, 69, 70, 71, 74, 75, 76, 79, 80, 84, 85, 89, 90 })
            Assert.Equal(1, reader.GetInt32(ordinal));
        foreach (var ordinal in new[] { 67, 68, 72, 73, 77, 78, 81, 82, 83, 86, 87, 88, 91, 92, 93, 97, 98 })
            Assert.True(reader.IsDBNull(ordinal) || reader.GetInt32(ordinal) == 0);
        Assert.Equal(1, reader.GetInt32(94));
        Assert.Equal(1, reader.GetInt32(95));
        Assert.Equal(1, reader.GetInt32(96));
        Assert.Equal(1, reader.GetInt32(99));
        Assert.Equal(1, reader.GetInt32(100));
        Assert.True(reader.IsDBNull(101) || reader.GetInt32(101) == 0);
        Assert.True(reader.IsDBNull(102) || reader.GetInt32(102) == 0);
        Assert.True(reader.IsDBNull(103) || reader.GetInt32(103) == 0);
        Assert.Equal(1, reader.GetInt32(104));
        Assert.Equal(1, reader.GetInt32(105));
        Assert.True(reader.IsDBNull(106) || reader.GetInt32(106) == 0);
        Assert.True(reader.IsDBNull(107) || reader.GetInt32(107) == 0);
        Assert.True(reader.IsDBNull(108) || reader.GetInt32(108) == 0);
        Assert.Equal(1, reader.GetInt32(109));
        Assert.Equal(1, reader.GetInt32(110));
        Assert.True(reader.IsDBNull(111) || reader.GetInt32(111) == 0);
        Assert.Equal(1, reader.GetInt32(112));
        Assert.Equal(1, reader.GetInt32(113));
        Assert.True(reader.IsDBNull(114) || reader.GetInt32(114) == 0);
        Assert.True(reader.IsDBNull(115) || reader.GetInt32(115) == 0);
        Assert.True(reader.IsDBNull(116) || reader.GetInt32(116) == 0);
        Assert.Equal(1, reader.GetInt32(117));
        Assert.Equal(1, reader.GetInt32(118));
        Assert.True(reader.IsDBNull(119) || reader.GetInt32(119) == 0);
        Assert.True(reader.IsDBNull(120) || reader.GetInt32(120) == 0);
        Assert.True(reader.IsDBNull(121) || reader.GetInt32(121) == 0);
        Assert.Equal(1, reader.GetInt32(122));
        Assert.True(reader.IsDBNull(123) || reader.GetInt32(123) == 0);
        Assert.Equal(1, reader.GetInt32(124));
        Assert.Equal(1, reader.GetInt32(125));
        Assert.Equal(1, reader.GetInt32(126));
        Assert.True(reader.IsDBNull(127) || reader.GetInt32(127) == 0);
        Assert.True(reader.IsDBNull(128) || reader.GetInt32(128) == 0);
        await reader.DisposeAsync();

        await using var readAtUpdate = connection.CreateCommand();
        readAtUpdate.CommandText = "UPDATE dbo.InstitutionNotifications SET ReadAt = ReadAt WHERE 1 = 0;";
        await readAtUpdate.ExecuteNonQueryAsync();

        await using var titleUpdate = connection.CreateCommand();
        titleUpdate.CommandText = "UPDATE dbo.InstitutionNotifications SET Title = Title WHERE 1 = 0;";
        var titleUpdateException = await Assert.ThrowsAsync<SqlException>(
            () => titleUpdate.ExecuteNonQueryAsync());
        Assert.Equal(230, titleUpdateException.Number);
    }

[SqlServerApplicationPrincipalFact]
    public async Task ApplicationPrincipal_ShouldHaveMinimalInstitutionMessagingPermissions()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionStringEnvironmentVariable)
            ?? throw new InvalidOperationException($"{ConnectionStringEnvironmentVariable} is required for this integration test.");

        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await AssumeApplicationPrincipalAsync(connection);

        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT
                HAS_PERMS_BY_NAME('dbo.InstitutionConversations', 'OBJECT', 'SELECT'),
                HAS_PERMS_BY_NAME('dbo.InstitutionConversations', 'OBJECT', 'INSERT'),
                HAS_PERMS_BY_NAME('dbo.InstitutionConversations', 'OBJECT', 'UPDATE', 'LastMessageAt', 'COLUMN'),
                HAS_PERMS_BY_NAME('dbo.InstitutionConversations', 'OBJECT', 'DELETE'),
                HAS_PERMS_BY_NAME('dbo.InstitutionConversations', 'OBJECT', 'ALTER'),
                HAS_PERMS_BY_NAME('dbo.InstitutionConversationParticipants', 'OBJECT', 'SELECT'),
                HAS_PERMS_BY_NAME('dbo.InstitutionConversationParticipants', 'OBJECT', 'INSERT'),
                HAS_PERMS_BY_NAME('dbo.InstitutionConversationParticipants', 'OBJECT', 'UPDATE', 'LastReadAt', 'COLUMN'),
                HAS_PERMS_BY_NAME('dbo.InstitutionConversationParticipants', 'OBJECT', 'DELETE'),
                HAS_PERMS_BY_NAME('dbo.InstitutionConversationParticipants', 'OBJECT', 'ALTER'),
                HAS_PERMS_BY_NAME('dbo.InstitutionMessages', 'OBJECT', 'SELECT'),
                HAS_PERMS_BY_NAME('dbo.InstitutionMessages', 'OBJECT', 'INSERT'),
                HAS_PERMS_BY_NAME('dbo.InstitutionMessages', 'OBJECT', 'UPDATE'),
                HAS_PERMS_BY_NAME('dbo.InstitutionMessages', 'OBJECT', 'DELETE'),
                HAS_PERMS_BY_NAME('dbo.InstitutionMessages', 'OBJECT', 'ALTER');
            """;

        await using var reader = await command.ExecuteReaderAsync();
        Assert.True(await reader.ReadAsync());
        var expected = new[] { 1, 1, 1, 0, 0, 1, 1, 1, 0, 0, 1, 1, 0, 0, 0 };
        for (var ordinal = 0; ordinal < expected.Length; ordinal++)
            Assert.Equal(expected[ordinal], reader.GetInt32(ordinal));
    }

    [SqlServerApplicationPrincipalFact]
    public async Task ApplicationPrincipal_ShouldNotReadMigrationHistoryOrAlterTables()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionStringEnvironmentVariable);
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return;
        }

        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await AssumeApplicationPrincipalAsync(connection);

        await using (var readHistoryCommand = connection.CreateCommand())
        {
            readHistoryCommand.CommandText = "SELECT COUNT(*) FROM dbo.__EFMigrationsHistory;";
            var exception = await Assert.ThrowsAsync<SqlException>(
                () => readHistoryCommand.ExecuteScalarAsync());
            Assert.Contains(exception.Number, new[] { 229, 1088 });
        }

        await using (var alterCommand = connection.CreateCommand())
        {
            alterCommand.CommandText = "ALTER TABLE dbo.Students ADD __PrivilegeProbe int NULL;";
            var exception = await Assert.ThrowsAsync<SqlException>(
                () => alterCommand.ExecuteNonQueryAsync());
            Assert.Contains(exception.Number, new[] { 229, 1088 });
        }
    }
}

public sealed class SqlServerApplicationPrincipalFactAttribute : FactAttribute
{
    public SqlServerApplicationPrincipalFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(
            Environment.GetEnvironmentVariable("EDUNATION_SQLSERVER_APP_TEST_CONNECTION")))
        {
            Skip = "Set EDUNATION_SQLSERVER_APP_TEST_CONNECTION after configuring the dedicated SQL application principal.";
        }
    }
}
