using EduNation.Application.Abstractions.Tenancy;
using EduNation.Domain.Entities;
using EduNation.Infrastructure.Persistence;
using EduNation.Infrastructure.Persistence.Interceptors;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.Text.Json;

const string institutionACode = "EDUNATION-DEMO";


var apply = args.Contains("--apply", StringComparer.OrdinalIgnoreCase);
if (args.Any(argument => argument is not "--apply" and not "--help"))
    throw new ArgumentException("Supported arguments: --help or --apply.");
if (args.Contains("--help", StringComparer.OrdinalIgnoreCase))
{
    Console.WriteLine("EduNation official access account seeder. Default: dry run. Use --apply only against a fresh MonsterASP demo database. Requires ASPNETCORE_ENVIRONMENT=DemoSeed, EDUNATION_DEMO_SEED_CONNECTION and EDUNATION_DEMO_ACCOUNT_PASSWORDS_JSON with seven distinct strong passwords when applying.");
    return;
}

if (!string.Equals(Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT"), "DemoSeed", StringComparison.OrdinalIgnoreCase))
    throw new InvalidOperationException("Refusing to run: ASPNETCORE_ENVIRONMENT must be exactly DemoSeed.");

var connectionString = Environment.GetEnvironmentVariable("EDUNATION_DEMO_SEED_CONNECTION")
    ?? throw new InvalidOperationException("EDUNATION_DEMO_SEED_CONNECTION is required and must never be committed.");
var sql = new SqlConnectionStringBuilder(connectionString);
if (sql.IntegratedSecurity
    || string.IsNullOrWhiteSpace(sql.UserID)
    || string.IsNullOrWhiteSpace(sql.Password)
    || !sql.Encrypt
    || sql.TrustServerCertificate
    || !sql.DataSource.EndsWith(".public.databaseasp.net", StringComparison.OrdinalIgnoreCase)
    || string.IsNullOrWhiteSpace(sql.InitialCatalog))
{
    throw new InvalidOperationException(
        "Refusing to run: use the encrypted, certificate-validated remote connection string for the MonsterASP main database user.");
}

// This one-time seeder uses the database owner only for schema-seeded catalog and synthetic demo data.
// The running website must use the separate least-privilege application login.
var catalogConnectionString = connectionString;

var institutionAId = Guid.Parse("d1000000-0000-4000-8000-000000000101");

var accounts = new[]
{
    new TestAccount("superadmin", "superadmin@access.edunation.test", "SuperAdmin", "EduNation", "SuperAdmin"),
    new TestAccount("owner", "owner@access.edunation.test", "Owner", "EduNation", "Owner"),
    new TestAccount("admin", "admin@access.edunation.test", "Admin", "EduNation", "Admin"),
    new TestAccount("coordinator", "coordinator@access.edunation.test", "Coordinator", "EduNation", "Coordinator"),
    new TestAccount("teacher", "teacher@access.edunation.test", "Teacher", "EduNation", "Teacher"),
    new TestAccount("student", "student@access.edunation.test", "Student", "EduNation", "Student"),
    new TestAccount("guardian", "guardian@access.edunation.test", "Guardian", "EduNation", "Guardian")
};

Console.WriteLine("EduNation official access account setup");
Console.WriteLine($"Target: {sql.DataSource} / {sql.InitialCatalog}");
Console.WriteLine("No migrations, email delivery, or existing-record updates are performed.");
Console.WriteLine("Institutions to add: 1 Demo Academy institution (the existing Default Institution is preserved).");
Console.WriteLine("Accounts to add: 7; synthetic emails use the reserved .test domain.");
Console.WriteLine("");
Console.WriteLine("Profiles only: teacher, student and guardian. No sample courses, enrollments, attendance, grades or visitor account.");

// Validate the exact supplied credentials even during dry-run. Opening a connection is read-only;
// this catches authentication problems before the user attempts the transactional provisioning.
await using (var validationConnection = new SqlConnection(connectionString))
{
    await validationConnection.OpenAsync();
    Console.WriteLine("SQL CONNECTION VALIDATED. No database changes were made.");
}

if (!apply)
{
    Console.WriteLine("DRY RUN ONLY. No database changes were made. Re-run with --apply to create this data.");
    return;
}

var accountPasswordsJson = Environment.GetEnvironmentVariable("EDUNATION_DEMO_ACCOUNT_PASSWORDS_JSON")
    ?? throw new InvalidOperationException("EDUNATION_DEMO_ACCOUNT_PASSWORDS_JSON is required when applying.");
var accountPasswords = JsonSerializer.Deserialize<Dictionary<string, string>>(accountPasswordsJson)
    ?? throw new InvalidOperationException("The official account password map is invalid.");
if (accountPasswords.Count != accounts.Length
    || accounts.Any(account => !accountPasswords.TryGetValue(account.Key, out var password) || !IsStrongPassword(password))
    || accounts.Select(account => accountPasswords[account.Key]).Distinct(StringComparer.Ordinal).Count() != accounts.Length)
{
    throw new InvalidOperationException("Provide seven distinct strong passwords, one for each official account.");
}

var userIds = new Dictionary<string, string>(StringComparer.Ordinal);
await using var sharedConnection = new SqlConnection(connectionString);
await sharedConnection.OpenAsync();

// The seeder keeps one SQL connection and one transaction across its EF scopes.
// Set the tenant session explicitly before the transaction: EF's connection-open
// interceptor does not run when a connection is already open. RLS also protects
// AuditLogs, including the audit entry generated when the Demo institution is created.
await using (var sessionContextCommand = sharedConnection.CreateCommand())
{
    sessionContextCommand.CommandText = """
        EXEC sys.sp_set_session_context
            @key = N'InstitutionId',
            @value = @institutionId,
            @read_only = 1;
        """;
    sessionContextCommand.Parameters.Add(new SqlParameter("@institutionId", institutionAId));
    await sessionContextCommand.ExecuteNonQueryAsync();
}

await using var sharedTransaction = (SqlTransaction)await sharedConnection.BeginTransactionAsync();
await using (var globalProvider = CreateProvider(sharedConnection, sharedTransaction, null))
await using (var globalScope = globalProvider.CreateAsyncScope())
{
    var db = globalScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    await db.Database.UseTransactionAsync(sharedTransaction);
    var requiredPermissions = new[]
    {
        "institution.members.read", "institution.members.manage", "roles.read", "roles.manage",
        "students.read", "students.manage", "teachers.read", "teachers.manage",
        "courses.read", "courses.manage", "enrollments.read", "enrollments.manage",
        "attendance.read", "attendance.manage", "grades.read", "grades.manage",
        "academic-periods.read", "academic-periods.manage", "audit.read",
        "finance.read", "finance.charges.manage", "finance.payments.record",
        "finance.adjustments.approve", "finance.settings.manage"
    };
    var availablePermissions = await db.PermissionDefinitions.AsNoTracking()
        .Select(item => item.Code).ToListAsync();
    if (requiredPermissions.Except(availablePermissions, StringComparer.Ordinal).Any())
        throw new InvalidOperationException("The institution authorization schema is incomplete. No test data was created.");

    var existingInstitutions = await db.Institutions.IgnoreQueryFilters()
        .Where(item => item.Code == institutionACode)
        .Select(item => new { item.Id, item.Code }).ToListAsync();
    if (existingInstitutions.Count != 0)
        throw new InvalidOperationException("The official Demo Academy institution already exists. Use a fresh hosted database; no records were changed.");
    if (await db.EmailOutboxMessages.AnyAsync())
        throw new InvalidOperationException("The email outbox is not empty. Refusing to seed while email messages are pending.");

    if (existingInstitutions.Count == 0)
    {
        db.Institutions.Add(
            new Institution(institutionAId, "EduNation Demo Academy", institutionACode));
        await db.SaveChangesAsync();
    }

    var userManager = globalScope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
    foreach (var account in accounts)
    {
        var existingUser = await userManager.FindByEmailAsync(account.Email);
        if (existingUser is not null)
            throw new InvalidOperationException($"The official account {account.Email} already exists. Use a fresh hosted database; no password or existing account will be changed.");

        var user = new IdentityUser
        {
            UserName = account.Email,
            Email = account.Email,
            EmailConfirmed = true,
            LockoutEnabled = true
        };
        var accountPassword = accountPasswords[account.Key];

        var result = await userManager.CreateAsync(user, accountPassword);
        if (!result.Succeeded)
            throw new InvalidOperationException($"Could not create {account.Email}: {string.Join(", ", result.Errors.Select(error => error.Code))}");
        userIds.Add(account.Key, user.Id);
    }
}

// The global subject catalog and global Identity roles are created with the trusted database-owner connection.
await using (var catalogProvider = CreateProvider(sharedConnection, sharedTransaction, null))
await using (var catalogScope = catalogProvider.CreateAsyncScope())
{
    var catalogDb = catalogScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    await catalogDb.Database.UseTransactionAsync(sharedTransaction);
    var roleManager = catalogScope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    if (await roleManager.FindByNameAsync("SuperAdmin") is null)
    {
        var roleResult = await roleManager.CreateAsync(new IdentityRole("SuperAdmin"));
        if (!roleResult.Succeeded)
            throw new InvalidOperationException($"Could not create SuperAdmin role: {string.Join(", ", roleResult.Errors.Select(error => error.Code))}");
    }

    var userManager = catalogScope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
    var superAdmin = await userManager.FindByIdAsync(userIds["superadmin"])
        ?? throw new InvalidOperationException("SuperAdmin account was not found.");
    if (!await userManager.IsInRoleAsync(superAdmin, "SuperAdmin"))
    {
        var assignment = await userManager.AddToRoleAsync(superAdmin, "SuperAdmin");
        if (!assignment.Succeeded)
            throw new InvalidOperationException("Could not assign the SuperAdmin global role.");
    }
}

await SeedInstitutionAsync(sharedConnection, sharedTransaction, institutionAId, accounts, userIds);
await sharedTransaction.CommitAsync();
Console.WriteLine("SEVEN OFFICIAL ACCESS ACCOUNTS CREATED SUCCESSFULLY.");
Console.WriteLine("Each role account has its own distinct password. No passwords are printed.");
foreach (var account in accounts)
    Console.WriteLine($"{account.Email} | {account.Role}");
Console.WriteLine($"Institution A: {institutionAId} ({institutionACode})");

Console.WriteLine("All six institutional roles belong to the single Demo Academy institution; SuperAdmin is global.");
Console.WriteLine("Owner, Admin, Coordinator and SuperAdmin require MFA when their effective permissions demand it.");

static ServiceProvider CreateProvider(SqlConnection connection, SqlTransaction transaction, Guid? institutionId)
{
    var services = new ServiceCollection();
    services.AddLogging(builder => builder.SetMinimumLevel(LogLevel.Warning));
    services.AddDataProtection();
    services.AddScoped<ITenantContext>(_ => new SeederTenantContext(institutionId));
    services.AddScoped<TenantSessionContextInterceptor>();
    services.AddDbContext<ApplicationDbContext>((provider, options) =>
    {
        options.UseSqlServer(connection);

        options.AddInterceptors(provider.GetRequiredService<TenantSessionContextInterceptor>());
    });
    services.AddIdentityCore<IdentityUser>()
        .AddRoles<IdentityRole>()
        .AddEntityFrameworkStores<ApplicationDbContext>()
        .AddDefaultTokenProviders();
    return services.BuildServiceProvider();
}

static async Task SeedInstitutionAsync(
    SqlConnection connection,
    SqlTransaction transaction,
    Guid institutionId,
    IReadOnlyCollection<TestAccount> accounts,
    IReadOnlyDictionary<string, string> userIds,
    bool ownerOnly = false)
{
    await using var provider = CreateProvider(connection, transaction, institutionId);
    await using var scope = provider.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    await db.Database.UseTransactionAsync(transaction);
    var appliedPermissions = await db.PermissionDefinitions.AsNoTracking().Select(item => item.Code).ToListAsync();
    if (appliedPermissions.Count == 0)
        throw new InvalidOperationException("Permission catalog is empty. Apply the authorization migrations before seeding.");

    var roleNames = new[] { "Owner", "Admin", "Coordinator", "Teacher", "Student", "Guardian" };
    if (await db.InstitutionRoles.AnyAsync(role => roleNames.Contains(role.Name)))
        throw new InvalidOperationException("Demo roles already exist for this institution. Refusing to duplicate seeded data.");
    var roles = roleNames.Select(name => new InstitutionRole(
        institutionId, name, "Rol de demostración pública", isSystem: true)).ToArray();
    db.InstitutionRoles.AddRange(roles);
    await db.SaveChangesAsync();

    var coordinatorPermissions = new[]
    {
        "students.read", "teachers.read", "courses.read", "enrollments.read",
        "attendance.read", "attendance.manage", "grades.read", "academic-periods.read",
        "finance.read", "finance.charges.manage", "finance.payments.record"
    };
    foreach (var role in roles)
    {
        var permissions = role.Name switch
        {
            "Owner" or "Admin" => appliedPermissions.ToArray(),
            "Coordinator" => coordinatorPermissions,
            "Teacher" => new[] { "courses.read" },
            _ => Array.Empty<string>()
        };
        foreach (var permission in permissions)
        {
            if (!appliedPermissions.Contains(permission, StringComparer.Ordinal))
                throw new InvalidOperationException($"Required permission is missing: {permission}");
            db.InstitutionRolePermissions.Add(new InstitutionRolePermission(institutionId, role.Id, permission));
        }
    }

    var roleIds = roles.ToDictionary(role => role.Name, role => role.Id, StringComparer.Ordinal);
    var membershipAccounts = ownerOnly
        ? accounts.Where(account => account.Key == "owner")
        : accounts.Where(account => account.Key is "owner" or "admin" or "coordinator" or "teacher" or "student" or "guardian");
    foreach (var account in membershipAccounts)
    {
        db.UserInstitutions.Add(new UserInstitution(
            GetUserId(account), institutionId, account.Key == "owner" ? "Owner" : account.Role));
        db.UserInstitutionRoles.Add(new UserInstitutionRole(
            GetUserId(account), institutionId, roleIds[account.Role]));
    }
    await db.SaveChangesAsync();

    if (ownerOnly)
        return;

    var studentAccount = accounts.Single(account => account.Key == "student");
    var teacherAccount = accounts.Single(account => account.Key == "teacher");
    var guardianAccount = accounts.Single(account => account.Key == "guardian");
    var student = new Student(studentAccount.FirstName, studentAccount.LastName, studentAccount.Email, new DateOnly(2010, 5, 12));
    var teacher = new Teacher(teacherAccount.FirstName, teacherAccount.LastName, teacherAccount.Email);
    var guardian = new Guardian(guardianAccount.FirstName, guardianAccount.LastName, guardianAccount.Email);
    db.Students.Add(student);
    db.Teachers.Add(teacher);
    db.Guardians.Add(guardian);
    await db.SaveChangesAsync();

    string GetUserId(TestAccount account) => userIds.TryGetValue(account.Key, out var userId)
        ? userId
        : throw new InvalidOperationException($"Missing identity id for {account.Key}.");
}

static bool IsStrongPassword(string? password)
    => !string.IsNullOrWhiteSpace(password)
        && password.Length >= 12
        && password.Any(char.IsUpper)
        && password.Any(char.IsLower)
        && password.Any(char.IsDigit)
        && password.Any(character => !char.IsLetterOrDigit(character));

sealed record TestAccount(string Key, string Email, string Role, string FirstName, string LastName);

sealed class SeederTenantContext(Guid? institutionId) : ITenantContext
{
    public Guid? InstitutionId { get; } = institutionId;
    public string? UserId => "edunation-test-data-seeder";
    public bool IsSuperAdmin => false;
    public IReadOnlyCollection<Guid> AllowedInstitutionIds => InstitutionId.HasValue ? [InstitutionId.Value] : Array.Empty<Guid>();
}
