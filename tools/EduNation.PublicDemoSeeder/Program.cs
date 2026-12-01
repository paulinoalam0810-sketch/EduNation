using EduNation.Application.Abstractions.Tenancy;
using EduNation.Domain.Entities;
using EduNation.Infrastructure.Persistence;
using EduNation.Infrastructure.Persistence.Interceptors;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

const string institutionACode = "TEST-EDU-A";
const string institutionBCode = "TEST-EDU-B";

var apply = args.Contains("--apply", StringComparer.OrdinalIgnoreCase);
if (args.Any(argument => argument is not "--apply" and not "--help"))
    throw new ArgumentException("Supported arguments: --help or --apply.");
if (args.Contains("--help", StringComparer.OrdinalIgnoreCase))
{
    Console.WriteLine("EduNation public demo data seeder. Default: dry run. Use --apply only against a fresh MonsterASP demo database. Requires ASPNETCORE_ENVIRONMENT=DemoSeed, EDUNATION_DEMO_SEED_CONNECTION and separate EDUNATION_DEMO_VIEWER_PASSWORD / EDUNATION_DEMO_ADMIN_PASSWORD values when applying.");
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

var institutionAId = Guid.Parse("d1000000-0000-4000-8000-000000000001");
var institutionBId = Guid.Parse("d1000000-0000-4000-8000-000000000002");
var accounts = new[]
{
    new TestAccount("owner", "owner@edunation.test", "Owner", "Ana", "Administradora"),
    new TestAccount("coordinator", "coordinator@edunation.test", "Coordinator", "Carlos", "Coordinador"),
    new TestAccount("teacher", "teacher@edunation.test", "Teacher", "Laura", "Docente"),
    new TestAccount("student", "student@edunation.test", "Student", "Mateo", "Estudiante"),
    new TestAccount("guardian", "guardian@edunation.test", "Guardian", "Sofia", "Tutora"),
    new TestAccount("demostudent", "demo@edunation.test", "Student", "Demo", "Visitante"),
    new TestAccount("superadmin", "superadmin@edunation.test", "SuperAdmin", "Super", "Administrador")
};

Console.WriteLine("EduNation public demo data setup");
Console.WriteLine($"Target: {sql.DataSource} / {sql.InitialCatalog}");
Console.WriteLine("No migrations, email delivery, or existing-record updates are performed.");
Console.WriteLine("Institutions to add: 2 demo institutions (the existing Default Institution is preserved).");
Console.WriteLine("Accounts to add: 7; synthetic emails use the reserved .test domain.");
Console.WriteLine("Public visitor account: demo@edunation.test (synthetic Student profile).");
Console.WriteLine("Academic sample: student, teacher, guardian link, subject, course, period, section, enrollment, attendance, evaluation and grade.");
if (!apply)
{
    Console.WriteLine("DRY RUN ONLY. No database changes were made. Re-run with --apply to create this data.");
    return;
}

var visitorPassword = Environment.GetEnvironmentVariable("EDUNATION_DEMO_VIEWER_PASSWORD");
var adminPassword = Environment.GetEnvironmentVariable("EDUNATION_DEMO_ADMIN_PASSWORD");
if (!IsStrongPassword(visitorPassword) || !IsStrongPassword(adminPassword)
    || string.Equals(visitorPassword, adminPassword, StringComparison.Ordinal))
{
    throw new InvalidOperationException(
        "Set two different passwords in EDUNATION_DEMO_VIEWER_PASSWORD and EDUNATION_DEMO_ADMIN_PASSWORD. Each must be at least 12 characters and contain uppercase, lowercase, a digit and a symbol.");
}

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
    if (await db.EmailOutboxMessages.AnyAsync())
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

        var user = new IdentityUser
        {
            UserName = account.Email,
            Email = account.Email,
            EmailConfirmed = true,
            LockoutEnabled = true
        };
        var accountPassword = account.Key is "owner" or "coordinator" or "superadmin"
            ? adminPassword!
            : visitorPassword!;
        var result = await userManager.CreateAsync(user, accountPassword);
        if (!result.Succeeded)
            throw new InvalidOperationException($"Could not create {account.Email}: {string.Join(", ", result.Errors.Select(error => error.Code))}");
        userIds.Add(account.Key, user.Id);
    }
}

// The global subject catalog and global Identity roles are created with the trusted database-owner connection.
await using (var catalogProvider = CreateProvider(catalogConnectionString, null))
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
Console.WriteLine("PUBLIC DEMO DATA CREATED SUCCESSFULLY.");
Console.WriteLine("Visitor accounts use the separate public-demo password; Owner, Coordinator and SuperAdmin use the private admin password. No passwords are printed.");
foreach (var account in accounts)
    Console.WriteLine($"{account.Email} | {account.Role}");
Console.WriteLine($"Institution A: {institutionAId} ({institutionACode})");
Console.WriteLine($"Institution B: {institutionBId} ({institutionBCode})");
Console.WriteLine("Owner is a member of both institutions. Coordinator, Teacher, Student, Guardian and the public demo student belong only to institution A.");
Console.WriteLine("Owner, Coordinator and SuperAdmin require MFA setup at login, as enforced by the application.");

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
        : accounts.Where(account => account.Key is "owner" or "coordinator" or "teacher" or "student" or "guardian" or "demostudent");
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
    var demoStudentAccount = accounts.Single(account => account.Key == "demostudent");
    var teacherAccount = accounts.Single(account => account.Key == "teacher");
    var guardianAccount = accounts.Single(account => account.Key == "guardian");
    var student = new Student(studentAccount.FirstName, studentAccount.LastName, studentAccount.Email, new DateOnly(2010, 5, 12));
    var demoStudent = new Student(demoStudentAccount.FirstName, demoStudentAccount.LastName, demoStudentAccount.Email, new DateOnly(2011, 9, 8));
    var teacher = new Teacher(teacherAccount.FirstName, teacherAccount.LastName, teacherAccount.Email);
    var guardian = new Guardian(guardianAccount.FirstName, guardianAccount.LastName, guardianAccount.Email);
    db.Students.AddRange(student, demoStudent);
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
    var demoEnrollment = new Enrollment(demoStudent.Id, section.Id);
    db.Enrollments.AddRange(enrollment, demoEnrollment);
    await db.SaveChangesAsync();
    var today = DateOnly.FromDateTime(DateTime.UtcNow);
    var session = new AttendanceSession(section.Id, today, new TimeOnly(8, 0), "Clase de demostración");
    db.AttendanceSessions.Add(session);
    db.Attendances.AddRange(
        new Attendance(enrollment.Id, today, AttendanceStatus.Present, session.Id),
        new Attendance(demoEnrollment.Id, today, AttendanceStatus.Present, session.Id));
    var evaluation = new Evaluation(section.Id, "Evaluación inicial", "Registro de ejemplo.", 100m, 100m, today);
    db.Evaluations.Add(evaluation);
    await db.SaveChangesAsync();
    db.Grades.AddRange(
        new Grade(evaluation.Id, enrollment.Id, 95m, "Calificación de prueba."),
        new Grade(evaluation.Id, demoEnrollment.Id, 98m, "Calificación de demostración."));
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
