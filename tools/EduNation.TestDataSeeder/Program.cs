using EduNation.Application.Abstractions.Tenancy;
using EduNation.Domain.Entities;
using EduNation.Infrastructure.Persistence;
using EduNation.Infrastructure.Persistence.Interceptors;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

const string userSecretsId = "64625717-6c05-4845-805d-51f6c27358ba";
const string institutionACode = "TEST-EDU-A";
const string institutionBCode = "TEST-EDU-B";

var apply = args.Contains("--apply", StringComparer.OrdinalIgnoreCase);
var resetDemoMfa = args.Contains("--reset-demo-mfa", StringComparer.OrdinalIgnoreCase);
if (args.Any(argument => argument is not "--apply" and not "--reset-demo-mfa" and not "--help")
    || (apply && resetDemoMfa))
    throw new ArgumentException("Supported arguments: --help, --apply, or --reset-demo-mfa.");
if (args.Contains("--help", StringComparer.OrdinalIgnoreCase))
{
    Console.WriteLine("EduNation local test data seeder\nDefault: dry run. Use --apply to create local test data, or --reset-demo-mfa to reset MFA for the three local administrative demo accounts.\nRequires ASPNETCORE_ENVIRONMENT=Development and the EduNation API user secret. Set EDUNATION_TEST_DATABASE=EduNationE2E to target the isolated local test copy (default: EduNation).");
    return;
}

if (!string.Equals(Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT"), "Development", StringComparison.OrdinalIgnoreCase))
    throw new InvalidOperationException("Refusing to run: ASPNETCORE_ENVIRONMENT must be exactly Development.");

var secretsPath = Path.Combine(
    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
    "Microsoft", "UserSecrets", userSecretsId, "secrets.json");
var configuration = new ConfigurationBuilder()
    .AddJsonFile(secretsPath, optional: false)
    .Build();
var configuredConnectionString = configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection is missing from API user-secrets.");
var sql = new SqlConnectionStringBuilder(configuredConnectionString);
var localSqlExpressSources = new[]
{
    @".\SQLEXPRESS", @"(local)\SQLEXPRESS", @"localhost\SQLEXPRESS",
    $@"{Environment.MachineName}\SQLEXPRESS"
};
var requestedDatabase = Environment.GetEnvironmentVariable("EDUNATION_TEST_DATABASE");
if (string.IsNullOrWhiteSpace(requestedDatabase))
    requestedDatabase = "EduNation";
if (!new[] { "EduNation", "EduNationE2E" }.Contains(requestedDatabase, StringComparer.OrdinalIgnoreCase)
    || !localSqlExpressSources.Contains(sql.DataSource, StringComparer.OrdinalIgnoreCase))
    throw new InvalidOperationException("Refusing to run: only EduNation or the explicitly selected EduNationE2E database on this computer's SQL Server Express instance is allowed.");
sql.InitialCatalog = requestedDatabase;
var connectionString = sql.ConnectionString;
var localCatalogConnectionString = new SqlConnectionStringBuilder
{
    DataSource = sql.DataSource,
    InitialCatalog = sql.InitialCatalog,
    IntegratedSecurity = true,
    TrustServerCertificate = true,
    ApplicationName = "EduNation Test Seeder - Global Catalog Item Only"
}.ConnectionString;

if (resetDemoMfa)
{
    await using var resetProvider = CreateProvider(localCatalogConnectionString, null);
    await using var resetScope = resetProvider.CreateAsyncScope();
    var userManager = resetScope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
    var administrativeDemoEmails = new[]
    {
        "owner@edunation.test",
        "admin@edunation.test",
        "coordinator@edunation.test",
        "superadmin@edunation.test"
    };

    foreach (var email in administrativeDemoEmails)
    {
        var user = await userManager.FindByEmailAsync(email)
            ?? throw new InvalidOperationException($"Required local demo account was not found: {email}");
        var result = await userManager.SetTwoFactorEnabledAsync(user, false);
        if (!result.Succeeded)
            throw new InvalidOperationException($"Could not reset MFA for {email}: {string.Join(", ", result.Errors.Select(error => error.Code))}");
        var keyResult = await userManager.ResetAuthenticatorKeyAsync(user);
        if (!keyResult.Succeeded)
            throw new InvalidOperationException($"Could not rotate the authenticator key for {email}: {string.Join(", ", keyResult.Errors.Select(error => error.Code))}");
    }

    Console.WriteLine("MFA reset completed for the four local administrative demo accounts.");
    Console.WriteLine("Only the four exact local .test demo accounts were changed; no migrations, memberships or other users were modified.");
    return;
}

var institutionAId = Guid.Parse("d1000000-0000-4000-8000-000000000001");
var institutionBId = Guid.Parse("d1000000-0000-4000-8000-000000000002");
var accounts = new[]
{
    new TestAccount("owner", "owner@edunation.test", "Owner", "Ana", "Administradora"),
    new TestAccount("admin", "admin@edunation.test", "Admin", "Andrea", "Administradora"),
    new TestAccount("coordinator", "coordinator@edunation.test", "Coordinator", "Carlos", "Coordinador"),
    new TestAccount("teacher", "teacher@edunation.test", "Teacher", "Laura", "Docente"),
    new TestAccount("student", "student@edunation.test", "Student", "Mateo", "Estudiante"),
    new TestAccount("guardian", "guardian@edunation.test", "Guardian", "Sofia", "Tutora"),
    new TestAccount("superadmin", "superadmin@edunation.test", "SuperAdmin", "Super", "Administrador")
};

Console.WriteLine("EduNation test data setup");
Console.WriteLine($"Target: {sql.DataSource} / {sql.InitialCatalog}");
Console.WriteLine("No migrations, email delivery, or existing-record updates are performed.");
Console.WriteLine("Institutions to add: 2 demo institutions (the existing Default Institution is preserved).");
Console.WriteLine("Accounts to add: 7; synthetic emails use the reserved .test domain.");
Console.WriteLine("Academic sample: student, teacher, guardian link, subject, course, period, section, enrollment, attendance, evaluation and grade.");
if (!apply)
{
    Console.WriteLine("DRY RUN ONLY. No database changes were made. Re-run with --apply to create this data.");
    return;
}

var testPassword = Environment.GetEnvironmentVariable("EDUNATION_TEST_PASSWORD");

var userIds = new Dictionary<string, string>(StringComparer.Ordinal);
await using (var globalProvider = CreateProvider(connectionString, null))
await using (var globalScope = globalProvider.CreateAsyncScope())
{
    var db = globalScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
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
        .Where(item => item.Code == institutionACode || item.Code == institutionBCode)
        .Select(item => new { item.Id, item.Code }).ToListAsync();
    if (existingInstitutions.Count != 0
        && (existingInstitutions.Count != 2
            || !existingInstitutions.Any(item => item.Id == institutionAId && item.Code == institutionACode)
            || !existingInstitutions.Any(item => item.Id == institutionBId && item.Code == institutionBCode)))
        throw new InvalidOperationException("A partial or conflicting demo institution setup exists. No additional records were written.");
    if (await db.EmailOutboxMessages.AnyAsync(message => message.SentAt == null && message.DeadLetteredAt == null))
        throw new InvalidOperationException("The email outbox is not empty. Refusing to seed while email messages are pending.");

    if (existingInstitutions.Count == 0)
    {
        db.Institutions.AddRange(
            new Institution(institutionAId, "EduNation Demo Academy", institutionACode),
            new Institution(institutionBId, "EduNation Demo Institute B", institutionBCode));
        await db.SaveChangesAsync();
    }

    var userManager = globalScope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
    foreach (var account in accounts)
    {
        var existingUser = await userManager.FindByEmailAsync(account.Email);
        if (existingUser is not null)
        {
            if (!existingUser.EmailConfirmed)
                throw new InvalidOperationException($"Existing test account {account.Email} is not confirmed. Refusing to modify it.");
            userIds.Add(account.Key, existingUser.Id);
            continue;
        }

        if (string.IsNullOrWhiteSpace(testPassword)
            || testPassword.Length < 12
            || !testPassword.Any(char.IsUpper)
            || !testPassword.Any(char.IsLower)
            || !testPassword.Any(char.IsDigit)
            || !testPassword.Any(character => !char.IsLetterOrDigit(character)))
            throw new InvalidOperationException("Set EDUNATION_TEST_PASSWORD to a temporary password only when creating new local test accounts.");
        var user = new IdentityUser
        {
            UserName = account.Email,
            Email = account.Email,
            EmailConfirmed = true,
            LockoutEnabled = true
        };
        var result = await userManager.CreateAsync(user, testPassword);
        if (!result.Succeeded)
            throw new InvalidOperationException($"Could not create {account.Email}: {string.Join(", ", result.Errors.Select(error => error.Code))}");
        userIds.Add(account.Key, user.Id);
    }
}

// The global subject catalog and global Identity roles are restricted to the trusted local administrator.
await using (var catalogProvider = CreateProvider(localCatalogConnectionString, null))
await using (var catalogScope = catalogProvider.CreateAsyncScope())
{
    var catalogDb = catalogScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    if (!await catalogDb.SubjectCatalogItems.IgnoreQueryFilters().AnyAsync(item => item.Code == "TEST-MATH"))
    {
        catalogDb.SubjectCatalogItems.Add(new SubjectCatalogItem(
            "TEST-MATH", "Matemáticas (prueba)", "Elemento de catálogo exclusivo del entorno de pruebas."));
        await catalogDb.SaveChangesAsync();
    }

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

await SeedInstitutionAsync(connectionString, institutionAId, accounts, userIds);
await SeedInstitutionAsync(connectionString, institutionBId, accounts, userIds, ownerOnly: true);
Console.WriteLine("TEST DATA CREATED SUCCESSFULLY.");
Console.WriteLine("All accounts use the configured test password.");
foreach (var account in accounts)
    Console.WriteLine($"{account.Email} | {account.Role}");
Console.WriteLine($"Institution A: {institutionAId} ({institutionACode})");
Console.WriteLine($"Institution B: {institutionBId} ({institutionBCode})");
Console.WriteLine("Owner is a member of both institutions. Coordinator, Teacher, Student and Guardian belong only to institution A.");
Console.WriteLine("Owner, Admin, Coordinator, SuperAdmin and Teacher require MFA in this test dataset because their effective permissions include sensitive actions; Student and Guardian do not.");

static ServiceProvider CreateProvider(string connectionString, Guid? institutionId)
{
    var services = new ServiceCollection();
    services.AddLogging(builder => builder.SetMinimumLevel(LogLevel.Warning));
    services.AddDataProtection();
    services.AddScoped<ITenantContext>(_ => new SeederTenantContext(institutionId));
    services.AddScoped<TenantSessionContextInterceptor>();
    services.AddDbContext<ApplicationDbContext>((provider, options) =>
    {
        options.UseSqlServer(connectionString);
        options.AddInterceptors(provider.GetRequiredService<TenantSessionContextInterceptor>());
    });
    services.AddIdentityCore<IdentityUser>()
        .AddRoles<IdentityRole>()
        .AddEntityFrameworkStores<ApplicationDbContext>()
        .AddDefaultTokenProviders();
    return services.BuildServiceProvider();
}

static async Task SeedInstitutionAsync(
    string connectionString,
    Guid institutionId,
    IReadOnlyCollection<TestAccount> accounts,
    IReadOnlyDictionary<string, string> userIds,
    bool ownerOnly = false)
{
    await using var provider = CreateProvider(connectionString, institutionId);
    await using var scope = provider.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    var appliedPermissions = await db.PermissionDefinitions.AsNoTracking().Select(item => item.Code).ToListAsync();
    if (appliedPermissions.Count == 0)
        throw new InvalidOperationException("Permission catalog is empty. Apply the authorization migrations before seeding.");

    var roleNames = new[] { "Owner", "Admin", "Coordinator", "Teacher", "Student", "Guardian" };
    var roles = await db.InstitutionRoles
        .Where(role => roleNames.Contains(role.Name))
        .ToListAsync();
    if (roles.Count != 0 && roles.Count != roleNames.Length)
        throw new InvalidOperationException("The institution has a partial demo role set. Refusing to guess which roles should be changed.");
    if (roles.Count == 0)
    {
        roles = roleNames
            .Select(name => new InstitutionRole(institutionId, name, "Rol del conjunto de pruebas", isSystem: true))
            .ToList();
        db.InstitutionRoles.AddRange(roles);
        await db.SaveChangesAsync();
    }

    var coordinatorPermissions = new[]
    {
        "students.read", "teachers.read", "courses.read", "enrollments.read",
        "attendance.read", "attendance.manage", "grades.read", "academic-periods.read",
        "finance.read", "finance.charges.manage", "finance.payments.record"
    };
    var roleIds = roles.ToDictionary(role => role.Name, role => role.Id, StringComparer.Ordinal);
    var existingRolePermissions = await db.InstitutionRolePermissions.AsNoTracking()
        .Where(permission => permission.InstitutionId == institutionId
            && roleIds.Values.Contains(permission.InstitutionRoleId))
        .ToListAsync();
    foreach (var role in roles)
    {
        var permissions = role.Name switch
        {
            "Owner" or "Admin" => appliedPermissions.ToArray(),
            "Coordinator" => coordinatorPermissions,
            "Teacher" => new[] { "courses.read" },
            _ => Array.Empty<string>()
        };
        var existingCodes = existingRolePermissions
            .Where(permission => permission.InstitutionRoleId == role.Id)
            .Select(permission => permission.PermissionCode)
            .ToHashSet(StringComparer.Ordinal);
        foreach (var permission in permissions)
        {
            if (!appliedPermissions.Contains(permission, StringComparer.Ordinal))
                throw new InvalidOperationException($"Required permission is missing: {permission}");
            if (!existingCodes.Contains(permission))
                db.InstitutionRolePermissions.Add(new InstitutionRolePermission(institutionId, role.Id, permission));
        }
    }

    var membershipAccounts = ownerOnly
        ? accounts.Where(account => account.Key == "owner")
        : accounts.Where(account => account.Key is "owner" or "admin" or "coordinator" or "teacher" or "student" or "guardian");
    foreach (var account in membershipAccounts)
    {
        var userId = GetUserId(account);
        var expectedRoleId = roleIds[account.Role];
        var membership = await db.UserInstitutions.SingleOrDefaultAsync(
            item => item.UserId == userId && item.InstitutionId == institutionId);
        if (membership is null)
        {
            db.UserInstitutions.Add(new UserInstitution(
                userId, institutionId, account.Key == "owner" ? "Owner" : account.Role));
        }

        var assignments = await db.UserInstitutionRoles
            .Where(item => item.UserId == userId && item.InstitutionId == institutionId)
            .ToListAsync();
        if (assignments.Count > 1 || (assignments.Count == 1 && assignments[0].InstitutionRoleId != expectedRoleId))
            throw new InvalidOperationException($"The existing role assignment for {account.Email} does not match the expected demo role.");
        if (assignments.Count == 0)
            db.UserInstitutionRoles.Add(new UserInstitutionRole(userId, institutionId, expectedRoleId));
    }
    await db.SaveChangesAsync();

    if (ownerOnly)
        return;

    var studentAccount = accounts.Single(account => account.Key == "student");
    var teacherAccount = accounts.Single(account => account.Key == "teacher");
    var guardianAccount = accounts.Single(account => account.Key == "guardian");
    var existingStudent = await db.Students.SingleOrDefaultAsync(item => item.Email == studentAccount.Email);
    var existingTeacher = await db.Teachers.SingleOrDefaultAsync(item => item.Email == teacherAccount.Email);
    var existingGuardian = await db.Guardians.SingleOrDefaultAsync(item => item.Email == guardianAccount.Email);
    if (existingStudent is not null || existingTeacher is not null || existingGuardian is not null)
    {
        var completeAcademicSample = existingStudent is not null
            && existingTeacher is not null
            && existingGuardian is not null
            && await db.StudentGuardians.AnyAsync(item => item.StudentId == existingStudent.Id && item.GuardianId == existingGuardian.Id)
            && await db.InstitutionSubjects.AnyAsync()
            && await db.AcademicPeriods.AnyAsync(item => item.Code == "TEST-2026-2027")
            && await db.Courses.AnyAsync(item => item.Code == "TEST-MATH-01")
            && await db.CourseSections.AnyAsync()
            && await db.Enrollments.AnyAsync(item => item.StudentId == existingStudent.Id)
            && await db.AttendanceSessions.AnyAsync()
            && await db.Attendances.AnyAsync()
            && await db.Evaluations.AnyAsync()
            && await db.Grades.AnyAsync();
        if (!completeAcademicSample)
            throw new InvalidOperationException("A partial academic demo sample exists. Refusing to create duplicate records or guess how to repair it.");

        Console.WriteLine("The existing academic demo sample was verified and preserved.");
        return;
    }    var student = new Student(studentAccount.FirstName, studentAccount.LastName, studentAccount.Email, new DateOnly(2010, 5, 12));
    var teacher = new Teacher(teacherAccount.FirstName, teacherAccount.LastName, teacherAccount.Email);
    var guardian = new Guardian(guardianAccount.FirstName, guardianAccount.LastName, guardianAccount.Email);
    db.Students.Add(student);
    db.Teachers.Add(teacher);
    db.Guardians.Add(guardian);
    await db.SaveChangesAsync();

    var studentGuardian = new StudentGuardian(student.Id, guardian.Id, "Tutor", isPrimary: true);
    studentGuardian.Approve();
    db.StudentGuardians.Add(studentGuardian);
    var catalogSubject = await db.SubjectCatalogItems.IgnoreQueryFilters()
        .SingleAsync(item => item.Code == "TEST-MATH");
    var institutionSubject = new InstitutionSubject(catalogSubject.Id, "Matemáticas");
    db.InstitutionSubjects.Add(institutionSubject);
    var period = new AcademicPeriod(
        "Período de prueba 2026-2027", "TEST-2026-2027",
        DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-30)),
        DateOnly.FromDateTime(DateTime.UtcNow.AddDays(300)));
    db.AcademicPeriods.Add(period);
    var course = new Course("TEST-MATH-01", "Matemáticas I", "Curso de ejemplo para pruebas funcionales.", 4);
    db.Courses.Add(course);
    await db.SaveChangesAsync();

    var section = new CourseSection(course.Id, period.Id, teacher.Id, "TEST-A", "Sección de prueba", 30);
    section.AssignInstitutionSubject(institutionSubject.Id);
    db.CourseSections.Add(section);
    await db.SaveChangesAsync();

    var enrollment = new Enrollment(student.Id, section.Id);
    db.Enrollments.Add(enrollment);
    await db.SaveChangesAsync();
    var today = DateOnly.FromDateTime(DateTime.UtcNow);
    var session = new AttendanceSession(section.Id, today, new TimeOnly(8, 0), "Clase de demostración");
    db.AttendanceSessions.Add(session);
    db.Attendances.Add(new Attendance(enrollment.Id, today, AttendanceStatus.Present, session.Id));
    var evaluation = new Evaluation(section.Id, "Evaluación inicial", "Registro de ejemplo.", 100m, 100m, today);
    db.Evaluations.Add(evaluation);
    await db.SaveChangesAsync();
    db.Grades.Add(new Grade(evaluation.Id, enrollment.Id, 95m, "Calificación de prueba."));
    await db.SaveChangesAsync();

    string GetUserId(TestAccount account) => userIds.TryGetValue(account.Key, out var userId)
        ? userId
        : throw new InvalidOperationException($"Missing identity id for {account.Key}.");
}

sealed record TestAccount(string Key, string Email, string Role, string FirstName, string LastName);

sealed class SeederTenantContext(Guid? institutionId) : ITenantContext
{
    public Guid? InstitutionId { get; } = institutionId;
    public string? UserId => "edunation-test-data-seeder";
    public bool IsSuperAdmin => false;
    public IReadOnlyCollection<Guid> AllowedInstitutionIds => InstitutionId.HasValue ? [InstitutionId.Value] : Array.Empty<Guid>();
}
