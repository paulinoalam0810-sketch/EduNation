using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using EduNation.Application.Abstractions.Tenancy;

namespace EduNation.Infrastructure.Persistence
{
    public class ApplicationDbContextFactory : IDesignTimeDbContextFactory<ApplicationDbContext>
    {
        public ApplicationDbContext CreateDbContext(string[] args)
        {
            var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__MigrationConnection")
                ?? Environment.GetEnvironmentVariable("EDUNATION_SQLSERVER_MIGRATION_CONNECTION");

            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException(
                    "A dedicated migration connection is required. Set ConnectionStrings__MigrationConnection or EDUNATION_SQLSERVER_MIGRATION_CONNECTION; the runtime application principal must never be used for schema changes.");
            }

            var optionsBuilder = new DbContextOptionsBuilder<ApplicationDbContext>();
            optionsBuilder.UseSqlServer(connectionString);
            return new ApplicationDbContext(optionsBuilder.Options, new DefaultTenantContext());
        }
    }
}
