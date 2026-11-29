using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Data.SqlClient;

namespace EduNation.Application.Tests.Integration;

internal sealed class SqlServerApplicationLoginInterceptor : DbConnectionInterceptor
{
    private static bool RequiresImpersonation(DbConnection connection) =>
        connection is SqlConnection sqlConnection
        && new SqlConnectionStringBuilder(sqlConnection.ConnectionString).IntegratedSecurity;

    private static void AssumeApplicationLogin(DbConnection connection)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "EXECUTE AS LOGIN = N'edunation_app';";
        command.ExecuteNonQuery();
    }

    public override void ConnectionOpened(DbConnection connection, ConnectionEndEventData eventData)
    {
        if (RequiresImpersonation(connection))
            AssumeApplicationLogin(connection);
    }

    public override async Task ConnectionOpenedAsync(
        DbConnection connection,
        ConnectionEndEventData eventData,
        CancellationToken cancellationToken = default)
    {
        if (!RequiresImpersonation(connection))
            return;

        await using var command = connection.CreateCommand();
        command.CommandText = "EXECUTE AS LOGIN = N'edunation_app';";
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}