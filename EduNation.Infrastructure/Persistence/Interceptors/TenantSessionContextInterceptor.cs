using System.Data;
using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;
using EduNation.Application.Abstractions.Tenancy;

namespace EduNation.Infrastructure.Persistence.Interceptors
{
    /// <summary>
    /// Keeps the active institution identifier synchronized with the SQL Server
    /// session whenever EF Core opens a SQL Server connection. Tenant values are read-only for the logical connection and are reset by SqlClient before pooled connection reuse.
    /// </summary>
    public sealed class TenantSessionContextInterceptor : DbConnectionInterceptor
    {
        private readonly ITenantContext _tenantContext;

        public TenantSessionContextInterceptor(ITenantContext tenantContext)
        {
            _tenantContext = tenantContext ?? throw new ArgumentNullException(nameof(tenantContext));
        }

        public override void ConnectionOpened(DbConnection connection, ConnectionEndEventData eventData)
        {
            if (connection is not Microsoft.Data.SqlClient.SqlConnection)
            {
                return;
            }

            SetInstitutionContext(connection, _tenantContext.InstitutionId);
        }

        public override async Task ConnectionOpenedAsync(
            DbConnection connection,
            ConnectionEndEventData eventData,
            CancellationToken cancellationToken = default)
        {
            if (connection is not Microsoft.Data.SqlClient.SqlConnection)
            {
                return;
            }

            await SetInstitutionContextAsync(
                connection,
                _tenantContext.InstitutionId,
                cancellationToken);
        }

        private static void SetInstitutionContext(DbConnection connection, Guid? institutionId)
        {
            using var command = CreateSessionContextCommand(connection, institutionId);
            command.ExecuteNonQuery();
        }

        private static async Task SetInstitutionContextAsync(
            DbConnection connection,
            Guid? institutionId,
            CancellationToken cancellationToken)
        {
            await using var command = CreateSessionContextCommand(connection, institutionId);
            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        private static DbCommand CreateSessionContextCommand(
            DbConnection connection,
            Guid? institutionId)
        {
            var hasInstitution = institutionId.HasValue && institutionId.Value != Guid.Empty;
            var command = connection.CreateCommand();
            command.CommandText = """
                EXEC sys.sp_set_session_context
                    @key = N'InstitutionId',
                    @value = @institutionId,
                    @read_only = @readOnly;
                """;

            var institutionParameter = command.CreateParameter();
            institutionParameter.ParameterName = "@institutionId";
            institutionParameter.DbType = DbType.Guid;
            institutionParameter.Value = hasInstitution ? institutionId!.Value : DBNull.Value;
            command.Parameters.Add(institutionParameter);

            var readOnlyParameter = command.CreateParameter();
            readOnlyParameter.ParameterName = "@readOnly";
            readOnlyParameter.DbType = DbType.Boolean;
            readOnlyParameter.Value = hasInstitution;
            command.Parameters.Add(readOnlyParameter);

            return command;
        }
    }
}
