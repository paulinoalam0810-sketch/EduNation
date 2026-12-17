using System.Data.Common;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using EduNation.Application.Abstractions.Tenancy;
using EduNation.Infrastructure.Persistence;
using EduNation.Infrastructure.Persistence.Interceptors;

namespace EduNation.Application.Tests.Integration;

[Collection("SQL Server integration")]
public sealed class TenantRowLevelSecuritySqlServerTests
{
    private const string ConnectionStringEnvironmentVariable = "EDUNATION_SQLSERVER_TEST_CONNECTION";

    [SqlServerIntegrationFact]
    public async Task RowLevelSecurity_ShouldFilterRowsAndBlockCrossTenantWrites()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionStringEnvironmentVariable);
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return;
        }

        var institutionA = await GetExistingInstitutionIdAsync(connectionString);
        var institutionB = Guid.NewGuid();

        await using (var contextA = CreateContext(connectionString, institutionA))
        {
            await contextA.Database.OpenConnectionAsync();
            var connection = contextA.Database.GetDbConnection();
            await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync();

            await using (var createInstitutionCommand = connection.CreateCommand())
            {
                createInstitutionCommand.Transaction = transaction;
                createInstitutionCommand.CommandText = """
                    INSERT INTO dbo.Institutions (Id, Name, Code, CreatedAt, IsActive)
                    VALUES (@id, N'RLS Test Institution', @code, SYSDATETIMEOFFSET(), 1);
                    """;
                AddParameter(createInstitutionCommand, "@id", institutionB);
                AddParameter(createInstitutionCommand, "@code", $"RLS-{Guid.NewGuid():N}"[..8]);
                await createInstitutionCommand.ExecuteNonQueryAsync();
            }

            var studentId = Guid.NewGuid();
            await using (var seedStudentCommand = connection.CreateCommand())
            {
                seedStudentCommand.Transaction = transaction;
                seedStudentCommand.CommandText = """
                    INSERT INTO dbo.Students
                        (Id, FirstName, LastName, Email, DateOfBirth, CreatedAt, IsActive, InstitutionId)
                    VALUES
                        (@id, N'RLS', N'IsolationTest', @email, '2000-01-01',
                         SYSDATETIMEOFFSET(), 1, @institutionId);
                    """;
                AddParameter(seedStudentCommand, "@id", studentId);
                AddParameter(seedStudentCommand, "@email", $"rls-{Guid.NewGuid():N}@edunation.test");
                AddParameter(seedStudentCommand, "@institutionId", institutionA);
                await seedStudentCommand.ExecuteNonQueryAsync();
            }

            Assert.True(await ExecuteScalarAsync<int>(
                connection,
                "SELECT COUNT(*) FROM dbo.Students;",
                transaction: transaction) > 0);

            await using (var insertCommand = connection.CreateCommand())
            {
                insertCommand.Transaction = transaction;
                insertCommand.CommandText = """
                    INSERT INTO dbo.Students
                        (Id, FirstName, LastName, Email, DateOfBirth, CreatedAt, IsActive, InstitutionId)
                    VALUES
                        (@id, N'RLS', N'IsolationTest', @email, '2000-01-01',
                         SYSDATETIMEOFFSET(), 1, @institutionId);
                    """;
                AddParameter(insertCommand, "@id", Guid.NewGuid());
                AddParameter(insertCommand, "@email", $"rls-{Guid.NewGuid():N}@edunation.test");
                AddParameter(insertCommand, "@institutionId", institutionB);

                var insertException = await Assert.ThrowsAsync<SqlException>(
                    () => insertCommand.ExecuteNonQueryAsync());
                Assert.Equal(33504, insertException.Number);
            }

            await using (var updateCommand = connection.CreateCommand())
            {
                updateCommand.Transaction = transaction;
                updateCommand.CommandText = """
                    UPDATE dbo.Students
                    SET InstitutionId = @otherInstitutionId
                    WHERE Id = @studentId;
                    """;
                AddParameter(updateCommand, "@otherInstitutionId", institutionB);
                AddParameter(updateCommand, "@studentId", studentId);

                var updateException = await Assert.ThrowsAsync<SqlException>(
                    () => updateCommand.ExecuteNonQueryAsync());
                Assert.Equal(33504, updateException.Number);
            }

            var institutionAfterRejectedUpdate = await ExecuteScalarAsync<Guid>(
                connection,
                "SELECT InstitutionId FROM dbo.Students WHERE Id = @studentId;",
                transaction: transaction,
                parameters: ("@studentId", studentId));
            Assert.Equal(institutionA, institutionAfterRejectedUpdate);

            await transaction.RollbackAsync();
            await contextA.Database.CloseConnectionAsync();
        }

        await using (var contextB = CreateContext(connectionString, institutionB))
        {
            await contextB.Database.OpenConnectionAsync();
            var count = await ExecuteScalarAsync<int>(
                contextB.Database.GetDbConnection(),
                "SELECT COUNT(*) FROM dbo.Students;");
            Assert.Equal(0, count);
            await contextB.Database.CloseConnectionAsync();
        }

        await using (var contextWithoutTenant = CreateContext(connectionString, null))
        {
            await contextWithoutTenant.Database.OpenConnectionAsync();
            var count = await ExecuteScalarAsync<int>(
                contextWithoutTenant.Database.GetDbConnection(),
                "SELECT COUNT(*) FROM dbo.Students;");
            Assert.Equal(0, count);
            await contextWithoutTenant.Database.CloseConnectionAsync();
        }
    }

    [SqlServerIntegrationFact]
    public async Task RowLevelSecurity_ShouldIsolateCampusesAndAuditLogs()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionStringEnvironmentVariable);
        if (string.IsNullOrWhiteSpace(connectionString)) return;
        var institutionA = await GetExistingInstitutionIdAsync(connectionString);
        var institutionB = Guid.NewGuid();
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await AssumeApplicationPrincipalAsync(connection);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync();

        async Task SetTenant(Guid institutionId)
        {
            await using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = "EXEC sys.sp_set_session_context @key=N'InstitutionId', @value=@institutionId;";
            AddParameter(command, "@institutionId", institutionId);
            await command.ExecuteNonQueryAsync();
        }

        await using (var createInstitution = connection.CreateCommand())
        {
            createInstitution.Transaction = transaction;
            createInstitution.CommandText = """
                INSERT INTO dbo.Institutions(Id,Name,Code,CreatedAt,IsActive)
                VALUES(@id,N'RLS Campus Institution',@code,SYSDATETIMEOFFSET(),1);
                """;
            AddParameter(createInstitution, "@id", institutionB);
            AddParameter(createInstitution, "@code", $"RLS-{Guid.NewGuid():N}"[..8]);
            await createInstitution.ExecuteNonQueryAsync();
        }
        await SetTenant(institutionA);
        var campusId = Guid.NewGuid();
        await using (var insertCampus = connection.CreateCommand())
        {
            insertCampus.Transaction = transaction;
            insertCampus.CommandText = """
                INSERT INTO dbo.Campuses(Id,InstitutionId,Code,Name,Address,IsMain,IsActive,CreatedAt)
                VALUES(@id,@institutionId,'RLS-CAMPUS','RLS Campus',NULL,0,1,SYSDATETIMEOFFSET());
                """;
            AddParameter(insertCampus, "@id", campusId);
            AddParameter(insertCampus, "@institutionId", institutionA);
            await insertCampus.ExecuteNonQueryAsync();
        }
        Assert.Equal(1, await ExecuteScalarAsync<int>(connection,"SELECT COUNT(*) FROM dbo.Campuses WHERE Id=@id;",transaction,("@id",campusId)));

        await using (var crossTenantInsert = connection.CreateCommand())
        {
            crossTenantInsert.Transaction = transaction;
            crossTenantInsert.CommandText = """
                INSERT INTO dbo.Campuses(Id,InstitutionId,Code,Name,Address,IsMain,IsActive,CreatedAt)
                VALUES(NEWID(),@institutionId,'RLS-BLOCK','Cross tenant',NULL,0,1,SYSDATETIMEOFFSET());
                """;
            AddParameter(crossTenantInsert, "@institutionId", institutionB);
            var exception = await Assert.ThrowsAsync<SqlException>(() => crossTenantInsert.ExecuteNonQueryAsync());
            Assert.Equal(33504, exception.Number);
        }

        var auditId = Guid.NewGuid();
        await using (var insertAudit = connection.CreateCommand())
        {
            insertAudit.Transaction = transaction;
            insertAudit.CommandText = """
                INSERT INTO dbo.AuditLogs(Id,InstitutionId,ActorUserId,EntityType,EntityId,Action,ChangedFields,OccurredAt)
                VALUES(@id,@institutionId,N'rls-test',N'Campus',@entityId,N'Created',N'[]',SYSDATETIMEOFFSET());
                """;
            AddParameter(insertAudit, "@id", auditId);
            AddParameter(insertAudit, "@institutionId", institutionA);
            AddParameter(insertAudit, "@entityId", campusId.ToString());
            await insertAudit.ExecuteNonQueryAsync();
        }

        await SetTenant(institutionB);
        Assert.Equal(0, await ExecuteScalarAsync<int>(connection,"SELECT COUNT(*) FROM dbo.Campuses;",transaction));
        Assert.Equal(0, await ExecuteScalarAsync<int>(connection,"SELECT COUNT(*) FROM dbo.AuditLogs;",transaction));
        await transaction.RollbackAsync();
    }
    [SqlServerIntegrationFact]
    public async Task RowLevelSecurity_ShouldIsolateInstitutionRoleAssignmentsAndPermissions()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionStringEnvironmentVariable);
        if (string.IsNullOrWhiteSpace(connectionString)) return;

        var institutionA = await GetExistingInstitutionIdAsync(connectionString);
        var institutionB = Guid.NewGuid();
        var userId = Guid.NewGuid().ToString("N");
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await AssumeApplicationPrincipalAsync(connection);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync();

        async Task SetTenant(Guid institutionId)
        {
            await using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = "EXEC sys.sp_set_session_context @key=N'InstitutionId', @value=@institutionId;";
            AddParameter(command, "@institutionId", institutionId);
            await command.ExecuteNonQueryAsync();
        }

        await SetTenant(institutionA);
        var roleId = await ExecuteScalarAsync<Guid>(connection,
            "SELECT TOP (1) Id FROM dbo.InstitutionRoles WHERE InstitutionId=@institutionId AND NormalizedName=N'OWNER';",
            transaction, ("@institutionId", institutionA));

        await using (var insertUser = connection.CreateCommand())
        {
            insertUser.Transaction = transaction;
            insertUser.CommandText = """
                INSERT INTO dbo.AspNetUsers
                    (Id, UserName, NormalizedUserName, Email, NormalizedEmail, EmailConfirmed,
                     SecurityStamp, ConcurrencyStamp, PhoneNumberConfirmed, TwoFactorEnabled,
                     LockoutEnabled, AccessFailedCount)
                VALUES (@id, @userName, @normalizedUserName, @email, @normalizedEmail, 0,
                        N'rls-stamp', N'rls-concurrency', 0, 0, 1, 0);
                """;
            AddParameter(insertUser, "@id", userId);
            AddParameter(insertUser, "@userName", $"rls-{userId}@example.test");
            AddParameter(insertUser, "@normalizedUserName", $"RLS-{userId}@EXAMPLE.TEST");
            AddParameter(insertUser, "@email", $"rls-{userId}@example.test");
            AddParameter(insertUser, "@normalizedEmail", $"RLS-{userId}@EXAMPLE.TEST");
            await insertUser.ExecuteNonQueryAsync();
        }

        await using (var insertMembership = connection.CreateCommand())
        {
            insertMembership.Transaction = transaction;
            insertMembership.CommandText = """
                INSERT INTO dbo.UserInstitutions(UserId, InstitutionId, Role, Status, CreatedAt, SuspendedAt, RevokedAt)
                VALUES(@userId, @institutionId, N'Owner', N'Active', SYSDATETIMEOFFSET(), NULL, NULL);
                """;
            AddParameter(insertMembership, "@userId", userId);
            AddParameter(insertMembership, "@institutionId", institutionA);
            await insertMembership.ExecuteNonQueryAsync();
        }

        await using (var insertAssignment = connection.CreateCommand())
        {
            insertAssignment.Transaction = transaction;
            insertAssignment.CommandText = """
                INSERT INTO dbo.UserInstitutionRoles(UserId, InstitutionId, InstitutionRoleId)
                VALUES(@userId, @institutionId, @roleId);
                """;
            AddParameter(insertAssignment, "@userId", userId);
            AddParameter(insertAssignment, "@institutionId", institutionA);
            AddParameter(insertAssignment, "@roleId", roleId);
            await insertAssignment.ExecuteNonQueryAsync();
        }

        Assert.Equal(1, await ExecuteScalarAsync<int>(connection,
            "SELECT COUNT(*) FROM dbo.UserInstitutionRoles WHERE UserId=@userId;",
            transaction, ("@userId", userId)));
        Assert.True(await ExecuteScalarAsync<int>(connection,
            "SELECT COUNT(*) FROM dbo.InstitutionRolePermissions WHERE InstitutionId=@institutionId AND InstitutionRoleId=@roleId;",
            transaction, ("@institutionId", institutionA), ("@roleId", roleId)) > 0);

        await SetTenant(institutionB);
        Assert.Equal(0, await ExecuteScalarAsync<int>(connection,
            "SELECT COUNT(*) FROM dbo.UserInstitutionRoles WHERE UserId=@userId;",
            transaction, ("@userId", userId)));
        Assert.Equal(0, await ExecuteScalarAsync<int>(connection,
            "SELECT COUNT(*) FROM dbo.InstitutionRolePermissions WHERE InstitutionRoleId=@roleId;",
            transaction, ("@roleId", roleId)));

        var privacyRequestId = Guid.NewGuid();
        var retentionInstitutionId = institutionA;
        await SetTenant(institutionA);
        await using (var insertPrivacyRequest = connection.CreateCommand())
        {
            insertPrivacyRequest.Transaction = transaction;
            insertPrivacyRequest.CommandText = """
                INSERT INTO dbo.PrivacyRequests
                    (Id, InstitutionId, RequesterUserId, Type, Status, RequestedAt)
                VALUES (@id, @institutionId, @userId, N'Erasure', N'Pending', SYSDATETIMEOFFSET());
                """;
            AddParameter(insertPrivacyRequest, "@id", privacyRequestId);
            AddParameter(insertPrivacyRequest, "@institutionId", institutionA);
            AddParameter(insertPrivacyRequest, "@userId", userId);
            await insertPrivacyRequest.ExecuteNonQueryAsync();
        }
        await using (var insertRetention = connection.CreateCommand())
        {
            insertRetention.Transaction = transaction;
            insertRetention.CommandText = """
                INSERT INTO dbo.InstitutionDataRetentionPolicies (InstitutionId, UpdatedByUserId, UpdatedAt)
                VALUES (@institutionId, @userId, SYSDATETIMEOFFSET());
                """;
            AddParameter(insertRetention, "@institutionId", retentionInstitutionId);
            AddParameter(insertRetention, "@userId", userId);
            await insertRetention.ExecuteNonQueryAsync();
        }
        Assert.Equal(1, await ExecuteScalarAsync<int>(connection,
            "SELECT COUNT(*) FROM dbo.PrivacyRequests WHERE Id=@id;", transaction, ("@id", privacyRequestId)));
        Assert.Equal(1, await ExecuteScalarAsync<int>(connection,
            "SELECT COUNT(*) FROM dbo.InstitutionDataRetentionPolicies WHERE InstitutionId=@id;",
            transaction, ("@id", institutionA)));

        await SetTenant(institutionB);
        Assert.Equal(0, await ExecuteScalarAsync<int>(connection,
            "SELECT COUNT(*) FROM dbo.PrivacyRequests WHERE Id=@id;", transaction, ("@id", privacyRequestId)));
        Assert.Equal(0, await ExecuteScalarAsync<int>(connection,
            "SELECT COUNT(*) FROM dbo.InstitutionDataRetentionPolicies WHERE InstitutionId=@id;",
            transaction, ("@id", institutionA)));

        await transaction.RollbackAsync();
    }

    [SqlServerIntegrationFact]
    public async Task RowLevelSecurity_ShouldApplyFilterPredicatesToEveryTenantScopedTable()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionStringEnvironmentVariable);
        if (string.IsNullOrWhiteSpace(connectionString)) return;

        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await AssumeApplicationPrincipalAsync(connection);

        await using (var setTenant = connection.CreateCommand())
        {
            setTenant.CommandText = "EXEC sys.sp_set_session_context @key=N'InstitutionId', @value=@institutionId;";
            AddParameter(setTenant, "@institutionId", Guid.NewGuid());
            await setTenant.ExecuteNonQueryAsync();
        }

        var adminConnectionString = Environment.GetEnvironmentVariable("EDUNATION_SQLSERVER_ADMIN_TEST_CONNECTION");
        if (string.IsNullOrWhiteSpace(adminConnectionString))
        {
            var adminBuilder = new SqlConnectionStringBuilder(connectionString)
            {
                IntegratedSecurity = true,
                UserID = string.Empty,
                Password = string.Empty
            };
            adminConnectionString = adminBuilder.ConnectionString;
        }
        var protectedTables = new List<string>();
        await using (var metadataConnection = new SqlConnection(adminConnectionString))
        {
            await metadataConnection.OpenAsync();
            await using var metadata = metadataConnection.CreateCommand();
            metadata.CommandText = """
                SELECT OBJECT_NAME(target_object_id)
                FROM sys.security_predicates
                WHERE object_id = OBJECT_ID(N'Security.TenantIsolationPolicy')
                  AND predicate_type = 0
                ORDER BY OBJECT_NAME(target_object_id);
                """;
            await using var reader = await metadata.ExecuteReaderAsync();
            while (await reader.ReadAsync()) protectedTables.Add(reader.GetString(0));
        }

        Assert.Equal(39, protectedTables.Count);
        Assert.Contains("InstitutionConversations", protectedTables);
        Assert.Contains("InstitutionConversationParticipants", protectedTables);
        Assert.Contains("InstitutionMessages", protectedTables);
        Assert.Contains("FeeConcepts", protectedTables);
        Assert.Contains("InstitutionFinanceSettings", protectedTables);
        Assert.Contains("StudentCharges", protectedTables);
        Assert.Contains("StudentChargeAdjustments", protectedTables);
        Assert.Contains("StudentPayments", protectedTables);
        Assert.Contains("PaymentAllocations", protectedTables);
        Assert.Contains("CourseSchedules", protectedTables);
        Assert.Contains("InstitutionNotifications", protectedTables);
        Assert.Contains("InstitutionDocuments", protectedTables);
        Assert.Contains("InstitutionDocumentAccessLogs", protectedTables);
        Assert.Contains("PrivacyRequests", protectedTables);
        Assert.Contains("InstitutionDataRetentionPolicies", protectedTables);
        Assert.Contains("InstitutionRolePermissions", protectedTables);
        Assert.Contains("UserInstitutionRoles", protectedTables);
        Assert.DoesNotContain("EmailOutboxMessages", protectedTables);
        Assert.DoesNotContain("RefreshTokens", protectedTables);
        Assert.DoesNotContain("SuperAdminAccessGrants", protectedTables);
        Assert.DoesNotContain("SuperAdminAuditLogs", protectedTables);
        Assert.DoesNotContain("UserInstitutions", protectedTables);

        foreach (var table in protectedTables)
        {
            await using var command = connection.CreateCommand();
            command.CommandText = $"SELECT COUNT_BIG(*) FROM dbo.[{table.Replace("]", "]]", StringComparison.Ordinal)}];";
            var visibleRows = Convert.ToInt64(await command.ExecuteScalarAsync());
            Assert.Equal(0L, visibleRows);
        }
    }

    private static async Task AssumeApplicationPrincipalAsync(DbConnection connection)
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
    private static ApplicationDbContext CreateContext(string connectionString, Guid? institutionId)
    {
        var tenantContext = new DefaultTenantContext(institutionId);
        var interceptor = new TenantSessionContextInterceptor(tenantContext);
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer(connectionString)
            .AddInterceptors(new SqlServerApplicationLoginInterceptor(), interceptor)
            .Options;

        return new ApplicationDbContext(options, tenantContext);
    }

    private static async Task<Guid> GetExistingInstitutionIdAsync(string connectionString)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();

        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT TOP (1) Id FROM dbo.Institutions ORDER BY Id;";

        var result = await command.ExecuteScalarAsync();
        Assert.NotNull(result);
        return (Guid)result;
    }

    private static async Task<T> ExecuteScalarAsync<T>(
        DbConnection connection,
        string commandText,
        DbTransaction? transaction = null,
        params (string Name, object Value)[] parameters)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = commandText;
        command.Transaction = transaction;

        foreach (var (name, value) in parameters)
        {
            AddParameter(command, name, value);
        }

        var result = await command.ExecuteScalarAsync();
        Assert.NotNull(result);
        return (T)result;
    }

    private static void AddParameter(
        DbCommand command,
        string name,
        object value)
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = name;
        parameter.Value = value;
        command.Parameters.Add(parameter);
    }
}
