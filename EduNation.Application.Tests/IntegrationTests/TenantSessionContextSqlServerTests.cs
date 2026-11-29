using System.Data.Common;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using EduNation.Application.Abstractions.Tenancy;
using EduNation.Infrastructure.Persistence;
using EduNation.Infrastructure.Persistence.Interceptors;

namespace EduNation.Application.Tests.Integration;

[Collection("SQL Server integration")]
public sealed class TenantSessionContextSqlServerTests
{
    private const string ConnectionStringEnvironmentVariable = "EDUNATION_SQLSERVER_SESSION_CONTEXT_TEST_CONNECTION";

    [SqlServerSessionContextIntegrationFactAttribute]
    public async Task SqlServerSessionContext_ShouldBeSetAndClearedAcrossPooledConnections()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionStringEnvironmentVariable);
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return;
        }

        var institutionA = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        var institutionB = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");

        int firstSessionId;

        await using (var contextA = CreateContext(connectionString, institutionA))
        {
            await contextA.Database.OpenConnectionAsync();
            var session = await ReadSessionAsync(contextA);
            Assert.Equal(institutionA, session.InstitutionId);
            firstSessionId = session.SessionId;

            var connection = contextA.Database.GetDbConnection();
            await using (var tamperCommand = connection.CreateCommand())
            {
                tamperCommand.CommandText = """
                    EXEC sys.sp_set_session_context
                        @key = N'InstitutionId',
                        @value = @institutionId;
                    """;
                var parameter = tamperCommand.CreateParameter();
                parameter.ParameterName = "@institutionId";
                parameter.Value = institutionB;
                tamperCommand.Parameters.Add(parameter);

                await Assert.ThrowsAsync<SqlException>(
                    () => tamperCommand.ExecuteNonQueryAsync());
            }

            var sessionAfterTamperAttempt = await ReadSessionAsync(contextA);
            Assert.Equal(institutionA, sessionAfterTamperAttempt.InstitutionId);

            await contextA.Database.CloseConnectionAsync();
        }

        await using (var contextB = CreateContext(connectionString, institutionB))
        {
            await contextB.Database.OpenConnectionAsync();
            var session = await ReadSessionAsync(contextB);
            Assert.Equal(firstSessionId, session.SessionId);
            Assert.Equal(institutionB, session.InstitutionId);
            await contextB.Database.CloseConnectionAsync();
        }

        await using (var contextWithoutTenant = CreateContext(connectionString, null))
        {
            await contextWithoutTenant.Database.OpenConnectionAsync();
            var session = await ReadSessionAsync(contextWithoutTenant);
            Assert.Equal(firstSessionId, session.SessionId);
            Assert.Null(session.InstitutionId);
            await contextWithoutTenant.Database.CloseConnectionAsync();
        }
    }

private static ApplicationDbContext CreateContext(string connectionString, Guid? institutionId)
    {
        var tenantContext = new DefaultTenantContext(institutionId);
        var interceptor = new TenantSessionContextInterceptor(tenantContext);
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer(connectionString)
            .AddInterceptors(interceptor)
            .Options;

        return new ApplicationDbContext(options, tenantContext);
    }

    private static async Task<(int SessionId, Guid? InstitutionId)> ReadSessionAsync(
        ApplicationDbContext context)
    {
        var connection = context.Database.GetDbConnection();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT
                @@SPID,
                TRY_CONVERT(uniqueidentifier, SESSION_CONTEXT(N'InstitutionId'));
            """;

        await using var reader = await command.ExecuteReaderAsync();
        Assert.True(await reader.ReadAsync());

        var sessionId = reader.GetInt16(0);
        Guid? institutionId = reader.IsDBNull(1) ? null : reader.GetGuid(1);

        return (sessionId, institutionId);
    }
}

public sealed class SqlServerIntegrationFactAttribute : FactAttribute
{
    public SqlServerIntegrationFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(
            Environment.GetEnvironmentVariable("EDUNATION_SQLSERVER_TEST_CONNECTION")))
        {
            Skip = "Set EDUNATION_SQLSERVER_TEST_CONNECTION to run SQL Server integration tests.";
        }
    }
}

public sealed class SqlServerSessionContextIntegrationFactAttribute : FactAttribute
{
    public SqlServerSessionContextIntegrationFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(
            Environment.GetEnvironmentVariable("EDUNATION_SQLSERVER_SESSION_CONTEXT_TEST_CONNECTION")))
        {
            Skip = "Set EDUNATION_SQLSERVER_SESSION_CONTEXT_TEST_CONNECTION to run SQL Server session-context tests.";
        }
    }
}