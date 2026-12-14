using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Hosting;
using EduNation.API;
using EduNation.Application.Abstractions.Tenancy;
using EduNation.Domain.Entities;
using EduNation.Infrastructure.Persistence;

namespace EduNation.Application.Tests.Infrastructure
{
    public class CustomWebApplicationFactory : WebApplicationFactory<Program>
    {
        private readonly string _dataProtectionKeysPath = Path.Combine(
            Path.GetTempPath(), "EduNation.Tests", Guid.NewGuid().ToString("N"));
        private readonly string _connectionString;
        private readonly SqliteConnection _connection;

        public CustomWebApplicationFactory()
        {
            _connectionString = $"Data Source=EduNation.Tests.{Guid.NewGuid():N};Mode=Memory;Cache=Shared";
            _connection = new SqliteConnection(_connectionString);
            _connection.Open();
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureLogging(logging => logging.AddConsole());
            builder.UseSetting("ConnectionStrings:DefaultConnection", "Server=localhost;Database=EduNation.Tests;User Id=edunation_app;Password=TestOnlyPassword123!;TrustServerCertificate=True");
            builder.UseSetting("Jwt:Key", "EduNationDevelopmentKey_ChangeMe_1234567890!");
            builder.UseSetting("Jwt:Issuer", "EduNation");
            builder.UseSetting("Jwt:Audience", "EduNation");
            builder.UseSetting("App:PublicBaseUrl", "https://edunation.test");
            builder.UseSetting("DataProtection:KeysPath", _dataProtectionKeysPath);
            builder.UseSetting("Security:SuperAdminBootstrapKey", "TestOnlySuperAdminBootstrapKey_1234567890");

            builder.ConfigureServices(services =>
            {
                if (!services.Any(descriptor => descriptor.ServiceType == typeof(IWritableTenantContext)))
                    throw new InvalidOperationException("Production DI must register IWritableTenantContext before test overrides are applied.");

                services.RemoveAll<DbContextOptions<ApplicationDbContext>>();
                services.RemoveAll<ApplicationDbContext>();
                services.RemoveAll<IDbContextOptionsConfiguration<ApplicationDbContext>>();

                services.AddDbContext<ApplicationDbContext>(options => options.UseSqlite(_connectionString));
                services.RemoveAll<ITenantContext>();
                services.RemoveAll<IWritableTenantContext>();
                services.AddScoped<DefaultTenantContext>(provider =>
                    new DefaultTenantContext(
                        Guid.Parse("00000000-0000-0000-0000-000000000001"),
                        provider.GetRequiredService<IHttpContextAccessor>()));
                services.AddScoped<ITenantContext>(provider =>
                    provider.GetRequiredService<DefaultTenantContext>());
                services.AddScoped<IWritableTenantContext>(provider =>
                    provider.GetRequiredService<DefaultTenantContext>());
            });
        }

        protected override IHost CreateHost(IHostBuilder builder)
        {
            var host = base.CreateHost(builder);
            using var scope = host.Services.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            dbContext.Database.EnsureCreated();
            var defaultId = Guid.Parse("00000000-0000-0000-0000-000000000001");
            if (!dbContext.Institutions.Any(i => i.Id == defaultId))
            {
                dbContext.Institutions.Add(new Institution(defaultId, "Default Institution", "DEFAULT"));
                dbContext.SaveChanges();
            }
            var testCatalogSubject = dbContext.SubjectCatalogItems.SingleOrDefault(item => item.Code == "TEST-GENERAL");
            if (testCatalogSubject is null)
            {
                testCatalogSubject = new SubjectCatalogItem("TEST-GENERAL", "General subject");
                dbContext.SubjectCatalogItems.Add(testCatalogSubject);
                dbContext.SaveChanges();
            }
            if (!dbContext.InstitutionSubjects.Any(item => item.SubjectCatalogItemId == testCatalogSubject.Id))
            {
                dbContext.InstitutionSubjects.Add(new InstitutionSubject(testCatalogSubject.Id, testCatalogSubject.Name));
                dbContext.SaveChanges();
            }
            const string testUserId = "integration-test-user";
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
            var testUser = userManager.FindByIdAsync(testUserId).GetAwaiter().GetResult();
            if (testUser is null)
            {
                testUser = new IdentityUser
                {
                    Id = testUserId,
                    UserName = "integration-test-user",
                    Email = "integration-test-user@edunation.test",
                    EmailConfirmed = true
                };

                var creationResult = userManager.CreateAsync(testUser, "TestPassword123!").GetAwaiter().GetResult();
                if (!creationResult.Succeeded)
                {
                    throw new InvalidOperationException("Could not create the integration test user.");
                }
            }

            if (!dbContext.UserInstitutions.Any(item =>
                    item.UserId == testUserId && item.InstitutionId == defaultId))
            {
                dbContext.UserInstitutions.Add(new UserInstitution(testUserId, defaultId, "TestOperator"));
                dbContext.SaveChanges();
            }

            var permissionCodes = new[]
            {
                "institution.members.read", "institution.members.manage", "institution.settings.manage", "roles.read", "roles.manage",
                "students.read", "students.manage", "teachers.read", "teachers.manage",
                "courses.read", "courses.manage", "enrollments.read", "enrollments.manage",
                "attendance.read", "attendance.manage", "grades.read", "grades.manage",
                "academic-periods.read", "academic-periods.manage", "audit.read",
                "messages.read", "messages.send",
                "finance.read", "finance.charges.manage", "finance.payments.record",
                "finance.adjustments.approve", "finance.settings.manage", "privacy.manage"
            };
            foreach (var code in permissionCodes)
            {
                if (!dbContext.PermissionDefinitions.Any(item => item.Code == code))
                {
                    dbContext.PermissionDefinitions.Add(new PermissionDefinition(
                        code, code, code.Split('.')[0]));
                }
            }

            var roleNames = new[] { "Owner", "Admin", "Coordinator", "Teacher", "Student", "Guardian", "TestOperator" };
            var roles = new Dictionary<string, InstitutionRole>(StringComparer.OrdinalIgnoreCase);
            foreach (var roleName in roleNames)
            {
                var role = dbContext.InstitutionRoles.SingleOrDefault(
                    item => item.InstitutionId == defaultId && item.NormalizedName == roleName.ToUpperInvariant());
                if (role is null)
                {
                    role = new InstitutionRole(defaultId, roleName, isSystem: true);
                    dbContext.InstitutionRoles.Add(role);
                }
                roles[roleName] = role;
            }

            dbContext.SaveChanges();

            foreach (var role in roles.Values)
            {
                var rolePermissionCodes = role.NormalizedName switch
                {
                    "OWNER" or "ADMIN" => permissionCodes,
                    "COORDINATOR" => permissionCodes.Where(code => code is
                        "students.read" or "teachers.read" or "courses.read" or "enrollments.read"
                        or "attendance.read" or "attendance.manage" or "grades.read" or "academic-periods.read"
                        or "finance.read" or "finance.charges.manage" or "finance.payments.record"
                        or "messages.read" or "messages.send"),
                    "TEACHER" => permissionCodes.Where(code => code is
                        "courses.read" or "messages.read" or "messages.send"),
                    "TESTOPERATOR" => permissionCodes.Where(code =>
                        !code.StartsWith("institution.", StringComparison.Ordinal)
                        && !code.StartsWith("roles.", StringComparison.Ordinal)
                        && code != "audit.read"
                        && code != "privacy.manage"),
                    _ => Array.Empty<string>()
                };

                foreach (var code in rolePermissionCodes)
                {
                    if (!dbContext.InstitutionRolePermissions.Any(item =>
                            item.InstitutionId == defaultId
                            && item.InstitutionRoleId == role.Id
                            && item.PermissionCode == code))
                    {
                        dbContext.InstitutionRolePermissions.Add(
                            new InstitutionRolePermission(defaultId, role.Id, code));
                    }
                }
            }

            var testOperatorRole = roles["TestOperator"];
            if (!dbContext.UserInstitutionRoles.Any(item =>
                    item.UserId == testUserId
                    && item.InstitutionId == defaultId
                    && item.InstitutionRoleId == testOperatorRole.Id))
            {
                dbContext.UserInstitutionRoles.Add(
                    new UserInstitutionRole(testUserId, defaultId, testOperatorRole.Id));
            }

            dbContext.SaveChanges();
            return host;
        }

        public Guid DefaultInstitutionSubjectId
        {
            get
            {
                using var scope = Services.CreateScope();
                return scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().InstitutionSubjects
                    .AsNoTracking().Single(item => item.DisplayName == "General subject").Id;
            }
        }
        public new HttpClient CreateClient()
            => CreateAuthenticatedClient("TestOperator", Guid.Parse("00000000-0000-0000-0000-000000000001"));

        public HttpClient CreateAnonymousClient() => base.CreateClient();

        public HttpClient CreateAuthenticatedClient(string role, Guid? institutionId)
        {
            var client = base.CreateClient();
            using var scope = Services.CreateScope();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
            var testUser = userManager.FindByIdAsync("integration-test-user").GetAwaiter().GetResult()
                ?? throw new InvalidOperationException("Test identity user is missing.");
            var bearerOptions = Services.GetRequiredService<IOptionsMonitor<JwtBearerOptions>>()
                .Get(JwtBearerDefaults.AuthenticationScheme);
            var signingKey = bearerOptions.TokenValidationParameters.IssuerSigningKey as SymmetricSecurityKey
                ?? throw new InvalidOperationException("JWT bearer signing key is missing.");
            var token = CreateTestToken(
                role,
                institutionId,
                Encoding.UTF8.GetString(signingKey.Key),
                bearerOptions.TokenValidationParameters.ValidIssuer ?? "EduNation",
                bearerOptions.TokenValidationParameters.ValidAudience ?? "EduNation",
                testUser.SecurityStamp ?? string.Empty);

            client.DefaultRequestHeaders.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            return client;
        }

        private static string CreateTestToken(
            string role, Guid? institutionId, string key, string issuer, string audience, string securityStamp)
        {
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, "integration-test-user"),
                new(ClaimTypes.Email, "integration-test-user@edunation.test"),
                new("security_stamp", securityStamp)
            };
            claims.AddRange(role.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(value => new Claim(ClaimTypes.Role, value)));

            if (institutionId.HasValue)
            {
                claims.Add(new Claim("institution_id", institutionId.Value.ToString()));
            }

            var credentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
                SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: issuer,
                audience: audience,
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(30),
                signingCredentials: credentials);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        protected override void Dispose(bool disposing)
        {
            try
            {
                base.Dispose(disposing);
            }
            finally
            {
                if (disposing)
                {
                    _connection.Dispose();
                    if (Directory.Exists(_dataProtectionKeysPath))
                        Directory.Delete(_dataProtectionKeysPath, recursive: true);
                }
            }
        }
    }
}
