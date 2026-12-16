using Amazon.S3;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using EduNation.API.Exceptions;
using EduNation.API.Services;
using System.Text;
using System.Security.Cryptography.X509Certificates;
using EduNation.Application.Abstractions.Persistence;
using EduNation.Application.CreateStudent;
using EduNation.Application.Courses;
using EduNation.Application.DeactivateStudent;
using EduNation.Application.AcademicPeriods;
using EduNation.Application.Attendances;
using EduNation.Application.CourseSections;
using EduNation.Application.CourseSchedules;
using EduNation.Application.Enrollments;
using EduNation.Application.Grades;
using EduNation.Application.SearchAttendances;
using EduNation.Application.SearchTeachers;
using EduNation.Application.Teachers;
using EduNation.Application.GetAllStudents;
using EduNation.Application.SearchStudents;
using EduNation.Application.InstitutionReports;
using EduNation.Application.Finance;
using EduNation.Application.SuperAdminAudit;
using EduNation.Application.Institutions;
using EduNation.Application.GetStudentById;
using EduNation.Application.UpdateStudent;
using EduNation.Infrastructure.Persistence;
using EduNation.Infrastructure.Persistence.Repositories;
using EduNation.Infrastructure.Services;

var builder = WebApplication.CreateBuilder(args);

var isProduction = builder.Environment.IsProduction();
var isTesting = builder.Environment.IsEnvironment("Testing");
var isDemo = builder.Environment.IsEnvironment("Demo");
var financeEnabled = builder.Configuration.GetValue<bool?>("Features:FinanceEnabled") ?? isTesting;
var allowedLoginEmails = builder.Configuration.GetSection("Security:AllowedLoginEmails").Get<string[]>() ?? [];
var requiredAllowedLoginEmails = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
{
    "superadmin@access.edunation.test",
    "owner@access.edunation.test",
    "admin@access.edunation.test",
    "coordinator@access.edunation.test",
    "teacher@access.edunation.test",
    "student@access.edunation.test",
    "guardian@access.edunation.test"
};
if ((isProduction || isDemo)
    && (allowedLoginEmails.Length != requiredAllowedLoginEmails.Count
        || allowedLoginEmails.Distinct(StringComparer.OrdinalIgnoreCase).Count() != requiredAllowedLoginEmails.Count
        || !requiredAllowedLoginEmails.SetEquals(allowedLoginEmails)))
{
    throw new InvalidOperationException("Production and Demo require the exact seven approved EduNation login accounts in Security:AllowedLoginEmails.");
}

var documentStorageProvider = builder.Configuration["Documents:StorageProvider"] ?? "Local";
var malwareScanningProvider = builder.Configuration["Documents:MalwareScanning:Provider"]
    ?? (builder.Environment.IsDevelopment() || isTesting || isDemo ? "Disabled" : string.Empty);

if (isProduction && !string.Equals(documentStorageProvider, "S3", StringComparison.OrdinalIgnoreCase))
    throw new InvalidOperationException("Production requires a private S3-compatible document storage provider.");
if (isProduction && !string.Equals(malwareScanningProvider, "ClamAV", StringComparison.OrdinalIgnoreCase))
    throw new InvalidOperationException("Production requires ClamAV malware scanning; document uploads cannot run without it.");

if (string.Equals(documentStorageProvider, "S3", StringComparison.OrdinalIgnoreCase))
{
    var endpoint = builder.Configuration["Documents:S3:ServiceUrl"];
    var bucket = builder.Configuration["Documents:S3:Bucket"];
    var accessKey = builder.Configuration["Documents:S3:AccessKey"];
    var secretKey = builder.Configuration["Documents:S3:SecretKey"];
    var region = builder.Configuration["Documents:S3:Region"] ?? "auto";
    if (!Uri.TryCreate(endpoint, UriKind.Absolute, out var s3Uri)
        || s3Uri.Scheme != Uri.UriSchemeHttps
        || string.IsNullOrWhiteSpace(bucket)
        || string.IsNullOrWhiteSpace(accessKey)
        || string.IsNullOrWhiteSpace(secretKey))
        throw new InvalidOperationException("S3-compatible storage requires an HTTPS endpoint, bucket, access key and secret key from configuration.");

    builder.Services.AddSingleton<IAmazonS3>(_ => new AmazonS3Client(accessKey, secretKey, new AmazonS3Config
    {
        ServiceURL = endpoint,
        ForcePathStyle = true,
        AuthenticationRegion = region
    }));
}
else if (!string.Equals(documentStorageProvider, "Local", StringComparison.OrdinalIgnoreCase))
{
    throw new InvalidOperationException("Documents:StorageProvider must be Local or S3.");
}

if (string.Equals(malwareScanningProvider, "ClamAV", StringComparison.OrdinalIgnoreCase))
{
    if (string.IsNullOrWhiteSpace(builder.Configuration["Documents:MalwareScanning:ClamAv:Host"]))
        throw new InvalidOperationException("ClamAV host is required when malware scanning is enabled.");
    builder.Services.AddSingleton<IDocumentMalwareScanner, ClamAvDocumentMalwareScanner>();
}
else if ((builder.Environment.IsDevelopment() || isTesting || isDemo)
    && string.Equals(malwareScanningProvider, "Disabled", StringComparison.OrdinalIgnoreCase))
{
    builder.Services.AddSingleton<IDocumentMalwareScanner, UnscannedDocumentMalwareScanner>();
}
else
{
    throw new InvalidOperationException("Malware scanning must use ClamAV outside Development, Testing and the restricted Demo environment.");
}

var configuredDataProtectionKeysPath = builder.Configuration["DataProtection:KeysPath"];
if ((isProduction || isDemo) && string.IsNullOrWhiteSpace(configuredDataProtectionKeysPath))
{
    throw new InvalidOperationException(
        "Production requires an explicit persistent DataProtection:KeysPath outside the application directory.");
}
if (isProduction && !Path.IsPathRooted(configuredDataProtectionKeysPath!))
{
    throw new InvalidOperationException(
        "Production DataProtection:KeysPath must be an absolute path outside the application directory.");
}

var dataProtectionKeysPath = string.IsNullOrWhiteSpace(configuredDataProtectionKeysPath)
    ? Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "EduNation",
        "DataProtection-Keys")
    : Path.IsPathRooted(configuredDataProtectionKeysPath)
        ? configuredDataProtectionKeysPath
        : Path.Combine(builder.Environment.ContentRootPath, configuredDataProtectionKeysPath);

dataProtectionKeysPath = Path.GetFullPath(dataProtectionKeysPath);
if (isProduction)
{
    var contentRootPath = Path.GetFullPath(builder.Environment.ContentRootPath)
        .TrimEnd(Path.DirectorySeparatorChar);
    var contentRoot = contentRootPath + Path.DirectorySeparatorChar;
    if (string.Equals(dataProtectionKeysPath, contentRootPath, StringComparison.OrdinalIgnoreCase)
        || dataProtectionKeysPath.StartsWith(contentRoot, StringComparison.OrdinalIgnoreCase))
    {
        throw new InvalidOperationException(
            "Production DataProtection:KeysPath must be outside the application directory.");
    }
}
Directory.CreateDirectory(dataProtectionKeysPath);
var dataProtectionBuilder = builder.Services.AddDataProtection()
    .SetApplicationName("EduNation")
    .PersistKeysToFileSystem(new DirectoryInfo(dataProtectionKeysPath));

var dataProtectionCertificateThumbprint = builder.Configuration["DataProtection:CertificateThumbprint"];
if (!string.IsNullOrWhiteSpace(dataProtectionCertificateThumbprint))
{
    using var certificateStore = new X509Store(StoreName.My, StoreLocation.CurrentUser);
    certificateStore.Open(OpenFlags.ReadOnly);

    X509Certificate2? FindCertificate(string thumbprint) =>
        certificateStore.Certificates
            .Find(
                X509FindType.FindByThumbprint,
                thumbprint.Replace(" ", string.Empty),
                validOnly: false)
            .OfType<X509Certificate2>()
            .FirstOrDefault(item => item.HasPrivateKey);

    var activeCertificate = FindCertificate(dataProtectionCertificateThumbprint);
    if (activeCertificate is null
        || activeCertificate.NotBefore > DateTime.Now
        || activeCertificate.NotAfter <= DateTime.Now)
    {
        throw new InvalidOperationException(
            "The active Data Protection certificate must exist, have an accessible private key, and be currently valid.");
    }

    dataProtectionBuilder.ProtectKeysWithCertificate(activeCertificate);

    var decryptionThumbprints = builder.Configuration
        .GetSection("DataProtection:DecryptionCertificateThumbprints")
        .Get<string[]>() ?? [];
    var decryptionCertificates = new List<X509Certificate2> { activeCertificate };
    foreach (var thumbprint in decryptionThumbprints
        .Where(value => !string.IsNullOrWhiteSpace(value))
        .Distinct(StringComparer.OrdinalIgnoreCase))
    {
        var previousCertificate = FindCertificate(thumbprint);
        if (previousCertificate is null)
        {
            throw new InvalidOperationException(
                "A configured Data Protection decryption certificate with an accessible private key was not found.");
        }

        if (decryptionCertificates.All(item =>
            !string.Equals(item.Thumbprint, previousCertificate.Thumbprint, StringComparison.OrdinalIgnoreCase)))
        {
            decryptionCertificates.Add(previousCertificate);
        }
    }

    dataProtectionBuilder.UnprotectKeysWithAnyCertificate(decryptionCertificates.ToArray());
}
else if (!builder.Environment.IsDevelopment() && !isTesting && !isDemo)
{
    throw new InvalidOperationException(
        "Production requires DataProtection:CertificateThumbprint so the persistent key ring is encrypted at rest.");
}

var databaseConnectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(databaseConnectionString))
{
    throw new InvalidOperationException("The SQL Server connection string is not configured.");
}

var databaseConnection = new SqlConnectionStringBuilder(databaseConnectionString);
if (!isTesting
    && (databaseConnection.IntegratedSecurity
        || string.IsNullOrWhiteSpace(databaseConnection.UserID)
        || string.IsNullOrWhiteSpace(databaseConnection.Password)))
{
    throw new InvalidOperationException(
        "EduNation must connect to SQL Server using a dedicated SQL principal and a secret-managed password.");
}

if (isProduction && !string.Equals(databaseConnection.UserID, "edunation_app", StringComparison.OrdinalIgnoreCase))
{
    throw new InvalidOperationException("Production SQL Server access must use the dedicated edunation_app principal.");
}

if (isProduction && (!databaseConnection.Encrypt || databaseConnection.TrustServerCertificate))
{
    throw new InvalidOperationException(
        "Production SQL Server connections must use Encrypt=True and TrustServerCertificate=False with a trusted server certificate.");
}

if (isDemo && databaseConnection.Encrypt && databaseConnection.TrustServerCertificate)
{
    throw new InvalidOperationException(
        "Demo SQL Server connections must validate the server certificate when TLS encryption is enabled.");
}

if (isProduction || isDemo)
{
    var allowedHosts = builder.Configuration["AllowedHosts"];
    var publicBaseUrl = builder.Configuration["App:PublicBaseUrl"];

    if (string.IsNullOrWhiteSpace(allowedHosts)
        || allowedHosts.Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Any(host => host == "*"))
    {
        throw new InvalidOperationException("Production requires an explicit AllowedHosts allowlist without a wildcard entry.");
    }

    if (!Uri.TryCreate(publicBaseUrl, UriKind.Absolute, out var publicUri)
        || publicUri.Scheme != Uri.UriSchemeHttps)
    {
        throw new InvalidOperationException("Production requires an HTTPS App:PublicBaseUrl.");
    }
}

// Add services to the container.

builder.Services.AddControllers();
builder.Services.AddHealthChecks()
    .AddCheck<EduNation.API.Health.DatabaseHealthCheck>("database", tags: ["ready"]);
builder.Services.AddHsts(options =>
{
    options.MaxAge = TimeSpan.FromDays(365);
    options.IncludeSubDomains = true;
});
builder.Services.AddScoped<EduNation.Infrastructure.Persistence.Interceptors.TenantSessionContextInterceptor>();
builder.Services.AddDbContext<ApplicationDbContext>((serviceProvider, options) =>
{
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"));
    options.AddInterceptors(
        serviceProvider.GetRequiredService<EduNation.Infrastructure.Persistence.Interceptors.TenantSessionContextInterceptor>());
});

builder.Services.AddIdentity<IdentityUser, IdentityRole>(options =>
{
    options.Password.RequiredLength = 12;
    options.Password.RequireDigit = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireNonAlphanumeric = true;
    options.User.RequireUniqueEmail = true;
    options.SignIn.RequireConfirmedEmail = true;
    options.Lockout.AllowedForNewUsers = true;
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

var jwtKey = builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException("JWT signing key must be configured through a secret provider.");
if (Encoding.UTF8.GetByteCount(jwtKey) < 32)
{
    throw new InvalidOperationException("JWT signing key must contain at least 256 bits.");
}
var jwtIssuer = builder.Configuration["Jwt:Issuer"];
var jwtAudience = builder.Configuration["Jwt:Audience"];
if ((isProduction || isDemo) && (string.IsNullOrWhiteSpace(jwtIssuer) || string.IsNullOrWhiteSpace(jwtAudience)))
{
    throw new InvalidOperationException(
        "Production requires explicit Jwt:Issuer and Jwt:Audience values.");
}

jwtIssuer ??= "EduNation";
jwtAudience ??= "EduNation";

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ClockSkew = TimeSpan.Zero,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtIssuer,
        ValidAudience = jwtAudience,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
    };
    options.Events = new JwtBearerEvents
    {
        OnAuthenticationFailed = context =>
        {
            context.HttpContext.RequestServices
                .GetRequiredService<ILogger<Program>>()
                .LogWarning(context.Exception, "JWT authentication failed.");
            return Task.CompletedTask;
        }
    };
});

builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});
builder.Services.AddSingleton<IAuthorizationPolicyProvider, EduNation.API.Security.PermissionPolicyProvider>();
builder.Services.AddScoped<IAuthorizationHandler, EduNation.API.Security.PermissionAuthorizationHandler>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("auth", httpContext =>
        System.Threading.RateLimiting.RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new System.Threading.RateLimiting.FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
    options.AddPolicy("auth-session", httpContext =>
        System.Threading.RateLimiting.RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new System.Threading.RateLimiting.FixedWindowRateLimiterOptions
            {
                PermitLimit = 60,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
    options.AddPolicy("invitation", httpContext =>
        System.Threading.RateLimiting.RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new System.Threading.RateLimiting.FixedWindowRateLimiterOptions
            {
                PermitLimit = 20,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
    options.AddPolicy("bootstrap", httpContext =>
        System.Threading.RateLimiting.RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new System.Threading.RateLimiting.FixedWindowRateLimiterOptions
            {
                PermitLimit = 3,
                Window = TimeSpan.FromMinutes(5),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
    options.AddPolicy("document-upload", httpContext =>
        System.Threading.RateLimiting.RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new System.Threading.RateLimiting.FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
    options.AddPolicy("privacy-export", httpContext =>
        System.Threading.RateLimiting.RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new System.Threading.RateLimiting.FixedWindowRateLimiterOptions
            {
                PermitLimit = 3,
                Window = TimeSpan.FromMinutes(5),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
});
builder.Services.AddScoped<EduNation.API.Security.RefreshTokenService>();
builder.Services.AddScoped<EduNation.Application.Abstractions.Persistence.IEmailSender, EduNation.API.Services.SmtpEmailSender>();
builder.Services.AddScoped<IRefreshTokenRevoker>(serviceProvider =>
    serviceProvider.GetRequiredService<EduNation.API.Security.RefreshTokenService>());
builder.Services.AddScoped<EduNation.API.Security.TenantContext>();
builder.Services.AddScoped<EduNation.Application.Abstractions.Tenancy.ITenantContext>(
    serviceProvider => serviceProvider.GetRequiredService<EduNation.API.Security.TenantContext>());
builder.Services.AddScoped<EduNation.Application.Abstractions.Tenancy.IWritableTenantContext>(
    serviceProvider => serviceProvider.GetRequiredService<EduNation.API.Security.TenantContext>());

builder.Services.AddScoped<IInstitutionAcademicReportRepository, InstitutionAcademicReportRepository>();
builder.Services.AddScoped<GetAcademicPeriodAcademicOverviewUseCase>();
builder.Services.AddScoped<GetAcademicPeriodAttendanceOverviewUseCase>();
builder.Services.AddScoped<ISuperAdminAuditRepository, SuperAdminAuditRepository>();
builder.Services.AddScoped<IInstitutionRoleRepository, InstitutionRoleRepository>();
builder.Services.AddScoped<IMyAcademicRepository, MyAcademicRepository>();
builder.Services.AddScoped<IFinanceRepository, FinanceRepository>();
builder.Services.AddScoped<InstitutionFinanceService>();
builder.Services.AddScoped<IAuthPersistenceRepository, AuthPersistenceRepository>();
builder.Services.AddScoped<IInstitutionMemberManagementService, InstitutionMemberManagementService>();
builder.Services.AddScoped<ISuperAdminBootstrapService, SuperAdminBootstrapService>();
builder.Services.AddScoped<IInstitutionInvitationManagementService, InstitutionInvitationManagementService>();
builder.Services.AddScoped<EmailOutboxProcessor>();
builder.Services.AddScoped<IInstitutionNotificationService, InstitutionNotificationService>();
builder.Services.AddScoped<EduNation.Application.Abstractions.Persistence.IInstitutionMessagingService, InstitutionMessagingService>();
if (string.Equals(documentStorageProvider, "S3", StringComparison.OrdinalIgnoreCase))
    builder.Services.AddSingleton<IInstitutionDocumentStorage, S3InstitutionDocumentStorage>();
else
    builder.Services.AddSingleton<IInstitutionDocumentStorage, EncryptedLocalInstitutionDocumentStorage>();
builder.Services.AddScoped<InstitutionDocumentService>();
builder.Services.AddSingleton(serviceProvider => serviceProvider.GetRequiredService<IDataProtectionProvider>()
    .CreateProtector(EmailOutboxProcessor.DataProtectionPurpose));

var emailDeliveryEnabled = builder.Configuration.GetValue<bool>("Email:Smtp:Enabled");
if (isProduction && emailDeliveryEnabled)
{
    var smtpHost = builder.Configuration["Email:Smtp:Host"];
    var smtpFrom = builder.Configuration["Email:Smtp:From"];
    var smtpUsername = builder.Configuration["Email:Smtp:Username"];
    var smtpPassword = builder.Configuration["Email:Smtp:Password"];
    var smtpSsl = builder.Configuration.GetValue<bool?>("Email:Smtp:EnableSsl");

    if (string.IsNullOrWhiteSpace(smtpHost)
        || string.IsNullOrWhiteSpace(smtpFrom)
        || (string.IsNullOrWhiteSpace(smtpUsername) != string.IsNullOrWhiteSpace(smtpPassword))
        || smtpSsl != true)
    {
        throw new InvalidOperationException(
            "Enabled production email requires SMTP host, sender, paired credentials when used, and TLS enabled.");
    }
}

if (emailDeliveryEnabled && !isTesting)
    builder.Services.AddHostedService<EmailOutboxBackgroundService>();
builder.Services.AddScoped<GetSuperAdminAuditLogsUseCase>();
builder.Services.AddScoped<RevokeSuperAdminAccessGrantUseCase>();
builder.Services.AddScoped<IInstitutionRepository, InstitutionRepository>();
builder.Services.AddScoped<GetInstitutionsUseCase>();
builder.Services.AddScoped<GetInstitutionByIdUseCase>();
builder.Services.AddScoped<UpdateInstitutionProfileUseCase>();
builder.Services.AddScoped<UpdateGlobalInstitutionUseCase>();
builder.Services.AddScoped<DeactivateInstitutionUseCase>();
builder.Services.AddScoped<GetInstitutionUsersUseCase>();
builder.Services.AddScoped<CreateInstitutionUseCase>();
builder.Services.AddScoped<IStudentRepository, StudentRepository>();
builder.Services.AddScoped<ICourseRepository, CourseRepository>();
builder.Services.AddScoped<IAcademicPeriodRepository, AcademicPeriodRepository>();
builder.Services.AddScoped<IEnrollmentRepository, EnrollmentRepository>();
builder.Services.AddScoped<ITeacherRepository, TeacherRepository>();
builder.Services.AddScoped<ICourseSectionRepository, CourseSectionRepository>();
builder.Services.AddScoped<ICourseScheduleRepository, CourseScheduleRepository>();
builder.Services.AddScoped<CourseScheduleService>();
        builder.Services.AddScoped<IInstitutionSubjectRepository, InstitutionSubjectRepository>();
builder.Services.AddScoped<IAcademicAdministrationRepository, AcademicAdministrationRepository>();
builder.Services.AddScoped<IAuditLogRepository, AuditLogRepository>();
builder.Services.AddScoped<EduNation.Application.AuditLogs.GetAuditLogsUseCase>();
builder.Services.AddScoped<EduNation.Application.AcademicAdministration.AcademicAdministrationService>();
builder.Services.AddScoped<IAttendanceRepository, AttendanceRepository>();
builder.Services.AddScoped<IAttendanceSessionRepository, AttendanceSessionRepository>();
builder.Services.AddScoped<IEvaluationRepository, EvaluationRepository>();
builder.Services.AddScoped<IGradeRepository, GradeRepository>();
builder.Services.AddScoped<CreateCourseUseCase>();
builder.Services.AddScoped<GetCourseByIdUseCase>();
builder.Services.AddScoped<GetAllCoursesUseCase>();
builder.Services.AddScoped<UpdateCourseUseCase>();
builder.Services.AddScoped<DeactivateCourseUseCase>();
builder.Services.AddScoped<CreateAcademicPeriodUseCase>();
builder.Services.AddScoped<GetAcademicPeriodByIdUseCase>();
builder.Services.AddScoped<GetAllAcademicPeriodsUseCase>();
builder.Services.AddScoped<UpdateAcademicPeriodUseCase>();
builder.Services.AddScoped<DeactivateAcademicPeriodUseCase>();
builder.Services.AddScoped<CreateEnrollmentUseCase>();
builder.Services.AddScoped<GetEnrollmentByIdUseCase>();
builder.Services.AddScoped<GetAllEnrollmentsUseCase>();
builder.Services.AddScoped<GetEnrollmentsByStudentUseCase>();
builder.Services.AddScoped<GetEnrollmentsByStudentIdUseCase>();
builder.Services.AddScoped<GetEnrollmentsByCourseSectionUseCase>();
builder.Services.AddScoped<GetEnrollmentsByCourseSectionIdUseCase>();

builder.Services.AddScoped<CancelEnrollmentUseCase>();
builder.Services.AddScoped<GetEnrollmentHistoryUseCase>();
builder.Services.AddScoped<CreateTeacherUseCase>();
builder.Services.AddScoped<GetTeacherByIdUseCase>();
builder.Services.AddScoped<GetAllTeachersUseCase>();
builder.Services.AddScoped<UpdateTeacherUseCase>();
builder.Services.AddScoped<DeactivateTeacherUseCase>();
builder.Services.AddScoped<SearchTeachersUseCase>();
builder.Services.AddScoped<CreateCourseSectionUseCase>();
builder.Services.AddScoped<GetCourseSectionByIdUseCase>();
builder.Services.AddScoped<GetAllCourseSectionsUseCase>();
builder.Services.AddScoped<GetCourseSectionsUseCase>();
builder.Services.AddScoped<GetCourseSectionsByCourseUseCase>();
builder.Services.AddScoped<GetCourseSectionsByCourseIdUseCase>();
builder.Services.AddScoped<GetCourseSectionsByAcademicPeriodUseCase>();
builder.Services.AddScoped<GetCourseSectionsByAcademicPeriodIdUseCase>();
builder.Services.AddScoped<GetCourseSectionsByTeacherUseCase>();
builder.Services.AddScoped<GetCourseSectionsByTeacherIdUseCase>();
builder.Services.AddScoped<UpdateCourseSectionUseCase>();
builder.Services.AddScoped<DeactivateCourseSectionUseCase>();
builder.Services.AddScoped<CreateAttendanceUseCase>();
builder.Services.AddScoped<CreateAttendanceSessionUseCase>();
builder.Services.AddScoped<GetAttendanceSessionsBySectionAndDateUseCase>();
builder.Services.AddScoped<GetAttendanceByIdUseCase>();
builder.Services.AddScoped<GetAttendanceByStudentUseCase>();
builder.Services.AddScoped<GetAttendanceByCourseSectionAndDateUseCase>();
builder.Services.AddScoped<UpdateAttendanceUseCase>();
builder.Services.AddScoped<SearchAttendancesUseCase>();
builder.Services.AddScoped<GetStudentAttendanceSummaryUseCase>();
builder.Services.AddScoped<GetCourseSectionAttendanceSummaryUseCase>();
builder.Services.AddScoped<CreateEvaluationUseCase>();
builder.Services.AddScoped<PublishEvaluationUseCase>();
builder.Services.AddScoped<GetEvaluationByIdUseCase>();
builder.Services.AddScoped<GetEvaluationsByCourseSectionUseCase>();
builder.Services.AddScoped<UpdateEvaluationUseCase>();
builder.Services.AddScoped<DeactivateEvaluationUseCase>();
builder.Services.AddScoped<CreateGradeUseCase>();
builder.Services.AddScoped<GetGradeByIdUseCase>();
builder.Services.AddScoped<GetGradesByStudentUseCase>();
builder.Services.AddScoped<GetGradesByEvaluationUseCase>();
builder.Services.AddScoped<GetGradesByCourseSectionUseCase>();
builder.Services.AddScoped<UpdateGradeUseCase>();
builder.Services.AddScoped<SearchGradesUseCase>();
builder.Services.AddScoped<GetStudentSectionResultUseCase>();
builder.Services.AddScoped<GetCourseSectionAcademicReportUseCase>();
builder.Services.AddScoped<CreateStudentUseCase>();
builder.Services.AddScoped<GetStudentByIdUseCase>();
builder.Services.AddScoped<GetAllStudentsUseCase>();
builder.Services.AddScoped<SearchStudentsUseCase>();
builder.Services.AddScoped<UpdateStudentUseCase>();
builder.Services.AddScoped<DeactivateStudentUseCase>();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseExceptionHandler();

app.Use(async (context, next) =>
{
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    context.Response.Headers["X-Frame-Options"] = "DENY";
    context.Response.Headers["Referrer-Policy"] = "no-referrer";
    context.Response.Headers["Permissions-Policy"] = "camera=(), geolocation=(), microphone=()";
    var isApiRequest = context.Request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase)
        || context.Request.Path.StartsWithSegments("/health", StringComparison.OrdinalIgnoreCase);
    context.Response.Headers["Content-Security-Policy"] = isApiRequest
        ? "default-src 'none'; base-uri 'none'; frame-ancestors 'none'; form-action 'none'"
        : "default-src 'self'; base-uri 'self'; object-src 'none'; frame-ancestors 'none'; form-action 'self'; img-src 'self' data: blob:; font-src 'self' data:; connect-src 'self'; script-src 'self'; style-src 'self' 'unsafe-inline'";
    context.Response.Headers["X-Permitted-Cross-Domain-Policies"] = "none";
    if (context.Request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase))
        context.Response.Headers.CacheControl = "no-store";
    await next();
});

if (!app.Environment.IsDevelopment())
    app.UseHsts();

app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/api/auth", StringComparison.OrdinalIgnoreCase))
    {
        context.Response.Headers.CacheControl = "no-store, no-cache, max-age=0";
        context.Response.Headers.Pragma = "no-cache";
        context.Response.Headers.Expires = DateTimeOffset.UnixEpoch.ToString("R");
    }

    await next();
});

app.UseHttpsRedirection();

app.UseDefaultFiles();
app.UseStaticFiles();

app.UseRateLimiter();
app.Use(async (context, next) =>
{
    if (!financeEnabled
        && (context.Request.Path.StartsWithSegments("/api/finance", StringComparison.OrdinalIgnoreCase)
            || context.Request.Path.StartsWithSegments("/api/my-finance", StringComparison.OrdinalIgnoreCase)))
    {
        context.Response.StatusCode = StatusCodes.Status404NotFound;
        return;
    }

    await next();
});
app.UseAuthentication();
app.UseMiddleware<EduNation.API.Security.TenantAccessMiddleware>();
app.UseAuthorization();

app.MapControllers();
var spaIndexPath = Path.Combine(
    app.Environment.WebRootPath ?? Path.Combine(app.Environment.ContentRootPath, "wwwroot"),
    "index.html");
if (File.Exists(spaIndexPath))
{
    app.MapGet("/", async context =>
    {
        context.Response.ContentType = "text/html; charset=utf-8";
        context.Response.Headers.CacheControl = "no-cache";
        await context.Response.SendFileAsync(spaIndexPath);
    }).AllowAnonymous();

    app.MapFallback("/api/{**path}", context =>
    {
        context.Response.StatusCode = StatusCodes.Status404NotFound;
        return Task.CompletedTask;
    }).RequireAuthorization();

    app.MapFallback(async context =>
    {
        if (context.Request.Path.StartsWithSegments("/api")
            || context.Request.Path.StartsWithSegments("/health")
            || (!HttpMethods.IsGet(context.Request.Method) && !HttpMethods.IsHead(context.Request.Method)))
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }

        context.Response.ContentType = "text/html; charset=utf-8";
        context.Response.Headers.CacheControl = "no-cache";
        await context.Response.SendFileAsync(spaIndexPath);
    }).AllowAnonymous();
}
app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = _ => false
}).AllowAnonymous();
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready")
}).AllowAnonymous();

app.Run();
