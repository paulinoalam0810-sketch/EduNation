using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using EduNation.Application.Abstractions.Tenancy;
using EduNation.Domain.Entities;
using EduNation.Domain.Entities.Finance;
using EduNation.Infrastructure.Persistence.Entities;

namespace EduNation.Infrastructure.Persistence
{
    public class ApplicationDbContext : IdentityDbContext<IdentityUser, IdentityRole, string>
    {
        private readonly ITenantContext _tenantContext;

        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options, ITenantContext tenantContext) : base(options)
        {
            _tenantContext = tenantContext ?? throw new ArgumentNullException(nameof(tenantContext));
        }

        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : this(options, new DefaultTenantContext())
        {
        }

        public DbSet<Student> Students => Set<Student>();
        public DbSet<Course> Courses => Set<Course>();
        public DbSet<AcademicPeriod> AcademicPeriods => Set<AcademicPeriod>();
        public DbSet<Enrollment> Enrollments => Set<Enrollment>();
        public DbSet<Teacher> Teachers => Set<Teacher>();
        public DbSet<CourseSection> CourseSections => Set<CourseSection>();
        public DbSet<CourseSchedule> CourseSchedules => Set<CourseSchedule>();
        public DbSet<Attendance> Attendances => Set<Attendance>();
        public DbSet<Evaluation> Evaluations => Set<Evaluation>();
        public DbSet<Grade> Grades => Set<Grade>();
        public DbSet<Institution> Institutions => Set<Institution>();
        public DbSet<UserInstitution> UserInstitutions => Set<UserInstitution>();
        public DbSet<InstitutionRole> InstitutionRoles => Set<InstitutionRole>();
        public DbSet<PermissionDefinition> PermissionDefinitions => Set<PermissionDefinition>();
        public DbSet<InstitutionRolePermission> InstitutionRolePermissions => Set<InstitutionRolePermission>();
        public DbSet<UserInstitutionRole> UserInstitutionRoles => Set<UserInstitutionRole>();
        public DbSet<InstitutionInvitation> InstitutionInvitations => Set<InstitutionInvitation>();
        public DbSet<EmailOutboxMessage> EmailOutboxMessages => Set<EmailOutboxMessage>();
        public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
        public DbSet<SuperAdminAuditLog> SuperAdminAuditLogs => Set<SuperAdminAuditLog>();
        public DbSet<SuperAdminAccessGrant> SuperAdminAccessGrants => Set<SuperAdminAccessGrant>();
        public DbSet<Campus> Campuses => Set<Campus>();
        public DbSet<EducationLevelDefinition> EducationLevelDefinitions => Set<EducationLevelDefinition>();
        public DbSet<InstitutionEducationLevel> InstitutionEducationLevels => Set<InstitutionEducationLevel>();
        public DbSet<EducationGrade> EducationGrades => Set<EducationGrade>();
        public DbSet<SubjectCatalogItem> SubjectCatalogItems => Set<SubjectCatalogItem>();
        public DbSet<InstitutionSubject> InstitutionSubjects => Set<InstitutionSubject>();
        public DbSet<SubjectCatalogRequest> SubjectCatalogRequests => Set<SubjectCatalogRequest>();
        public DbSet<AttendanceSession> AttendanceSessions => Set<AttendanceSession>();
        public DbSet<Guardian> Guardians => Set<Guardian>();
        public DbSet<StudentGuardian> StudentGuardians => Set<StudentGuardian>();
        public DbSet<EnrollmentHistory> EnrollmentHistories => Set<EnrollmentHistory>();
        public DbSet<StudentTransfer> StudentTransfers => Set<StudentTransfer>();
        public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
        public DbSet<InstitutionFinanceSettings> FinanceSettings => Set<InstitutionFinanceSettings>();
        public DbSet<FeeConcept> FeeConcepts => Set<FeeConcept>();
        public DbSet<StudentCharge> StudentCharges => Set<StudentCharge>();
        public DbSet<StudentChargeAdjustment> StudentChargeAdjustments => Set<StudentChargeAdjustment>();
        public DbSet<StudentPayment> StudentPayments => Set<StudentPayment>();
        public DbSet<PaymentAllocation> PaymentAllocations => Set<PaymentAllocation>();
        public DbSet<InstitutionNotification> InstitutionNotifications => Set<InstitutionNotification>();
        public DbSet<InstitutionConversation> InstitutionConversations => Set<InstitutionConversation>();
        public DbSet<InstitutionConversationParticipant> InstitutionConversationParticipants => Set<InstitutionConversationParticipant>();
        public DbSet<InstitutionMessage> InstitutionMessages => Set<InstitutionMessage>();
        public DbSet<InstitutionDocument> InstitutionDocuments => Set<InstitutionDocument>();
        public DbSet<InstitutionDocumentAccessLog> InstitutionDocumentAccessLogs => Set<InstitutionDocumentAccessLog>();
        public DbSet<PrivacyRequest> PrivacyRequests => Set<PrivacyRequest>();
        public DbSet<InstitutionDataRetentionPolicy> InstitutionDataRetentionPolicies => Set<InstitutionDataRetentionPolicy>();

        /// <summary>
        /// Institución activa leída en cada consulta. EF Core parametriza esta propiedad del contexto
        /// para no reutilizar el valor con el que se compiló el modelo.
        /// </summary>
        public Guid CurrentInstitutionId => _tenantContext.InstitutionId ?? Guid.Empty;

        public override int SaveChanges()
            => SaveChanges(acceptAllChangesOnSuccess: true);

        public override int SaveChanges(bool acceptAllChangesOnSuccess)
        {
            ApplyTenantRules();
            CaptureAuditEntries();
            return base.SaveChanges(acceptAllChangesOnSuccess);
        }

        public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
            => SaveChangesAsync(acceptAllChangesOnSuccess: true, cancellationToken);

        public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
        {
            ApplyTenantRules();
            CaptureAuditEntries();
            return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }

        private void ApplyTenantRules()
        {
            var historyChanges = ChangeTracker.Entries<EnrollmentHistory>()
                .Where(entry => entry.State is EntityState.Modified or EntityState.Deleted)
                .ToList();

            if (historyChanges.Count > 0)
                throw new InvalidOperationException("Enrollment history records are immutable and cannot be modified or deleted.");

            var auditLogChanges = ChangeTracker.Entries<SuperAdminAuditLog>()
                .Where(entry => entry.State is EntityState.Modified or EntityState.Deleted)
                .ToList();

            if (auditLogChanges.Count > 0)
            {
                throw new InvalidOperationException("SuperAdmin audit records are immutable and cannot be modified or deleted.");
            }

            var immutableAuditChanges = ChangeTracker.Entries<AuditLog>()
                .Where(entry => entry.State is EntityState.Modified or EntityState.Deleted)
                .ToList();
            if (immutableAuditChanges.Count > 0)
                throw new InvalidOperationException("Audit records are immutable and cannot be modified or deleted.");
            var documentAccessLogChanges = ChangeTracker.Entries<InstitutionDocumentAccessLog>()
                .Where(entry => entry.State is EntityState.Modified or EntityState.Deleted).ToList();
            if (documentAccessLogChanges.Count > 0)
                throw new InvalidOperationException("Document access audit records are immutable and cannot be modified or deleted.");

            var immutableFinancialChanges = ChangeTracker.Entries()
                .Where(entry => (entry.Entity is StudentPayment or PaymentAllocation or StudentChargeAdjustment)
                    && (entry.State is EntityState.Modified or EntityState.Deleted))
                .ToList();
            if (immutableFinancialChanges.Count > 0)
                throw new InvalidOperationException("Recorded payments, payment allocations and approved charge adjustments are immutable and cannot be modified or deleted.");

            var academicEntries = ChangeTracker
                .Entries()
                .Where(entry => IsTenantScopedEntity(entry.Entity)
                    && entry.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
                .ToList();

            if (academicEntries.Count == 0)
            {
                return;
            }

            if (_tenantContext.InstitutionId is not Guid tenantId || tenantId == Guid.Empty)
            {
                throw new InvalidOperationException("A valid institutional context is required.");
            }

            foreach (var entry in academicEntries)
            {
                var institutionProperty = entry.Property("InstitutionId");

                if (entry.State == EntityState.Added)
                {
                    institutionProperty.CurrentValue = tenantId;
                    continue;
                }

                var originalInstitutionId = (Guid)institutionProperty.OriginalValue!;
                if (originalInstitutionId != tenantId)
                {
                    throw new InvalidOperationException("Cross-tenant operation is not allowed.");
                }

                if (entry.State == EntityState.Modified
                    && institutionProperty.IsModified
                    && (Guid)institutionProperty.CurrentValue! != originalInstitutionId)
                {
                    throw new InvalidOperationException("InstitutionId cannot be changed.");
                }
            }
        }

        private void CaptureAuditEntries()
        {
            var entries = ChangeTracker.Entries()
                .Where(entry => entry.Entity is not AuditLog
                    && (IsAcademicEntity(entry.Entity) || entry.Entity is UserInstitution || entry.Entity is Institution)
                    && entry.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
                .ToList();
            if (entries.Count == 0) return;
            foreach (var entry in entries)
            {
                var institutionId = _tenantContext.InstitutionId;
                if (entry.Entity is UserInstitution)
                {
                    var institutionProperty = entry.Property("InstitutionId");
                    institutionId = (Guid?)(institutionProperty.CurrentValue ?? institutionProperty.OriginalValue);
                }
                else if (entry.Entity is Institution institution)
                {
                    institutionId = institution.Id;
                }
                if (!institutionId.HasValue)
                    throw new InvalidOperationException("A valid institutional context is required for audit logging.");

                var key = entry.Properties.FirstOrDefault(property => property.Metadata.IsPrimaryKey())?.CurrentValue?.ToString()
                    ?? entry.Properties.FirstOrDefault(property => property.Metadata.IsPrimaryKey())?.OriginalValue?.ToString()
                    ?? "unknown";
                var action = entry.State switch { EntityState.Added => "Created", EntityState.Modified => "Updated", EntityState.Deleted => "Deleted", _ => "Changed" };
                AuditLogs.Add(new AuditLog(institutionId.Value, _tenantContext.UserId ?? "system", entry.Metadata.ClrType.Name, key, action, BuildAuditSnapshot(entry)));
            }
        }
        private static string BuildAuditSnapshot(Microsoft.EntityFrameworkCore.ChangeTracking.EntityEntry entry)
        {
            var changes = new Dictionary<string, object?>();
            var properties = entry.Properties
                .Where(property => !property.Metadata.IsPrimaryKey()
                    && property.Metadata.Name != "InstitutionId"
                    && (entry.State is EntityState.Added or EntityState.Deleted || property.IsModified))
                .OrderBy(property => property.Metadata.Name, StringComparer.Ordinal)
                .ToList();
            var truncated = false;

            foreach (var property in properties)
            {
                var name = property.Metadata.Name;
                var sensitive = name.Contains("Email", StringComparison.OrdinalIgnoreCase)
                    || name.Contains("Phone", StringComparison.OrdinalIgnoreCase)
                    || name.Contains("Password", StringComparison.OrdinalIgnoreCase)
                    || name.Contains("Token", StringComparison.OrdinalIgnoreCase)
                    || name.Contains("Secret", StringComparison.OrdinalIgnoreCase)
                    || name.Contains("SecurityStamp", StringComparison.OrdinalIgnoreCase)
                    || name.Contains("DateOfBirth", StringComparison.OrdinalIgnoreCase)
                    || name.Contains("Address", StringComparison.OrdinalIgnoreCase)
                    || name.Contains("StorageKey", StringComparison.OrdinalIgnoreCase)
                    || name.Contains("Sha256", StringComparison.OrdinalIgnoreCase)
                    || name.Contains("UploadedByUserId", StringComparison.OrdinalIgnoreCase)
                    || ((entry.Entity is Student || entry.Entity is Teacher || entry.Entity is Guardian)
                        && (name == "FirstName" || name == "LastName"))
                    || (entry.Entity is PrivacyRequest
                        && (name == nameof(PrivacyRequest.Description) || name == nameof(PrivacyRequest.ResolutionNote)))
                    || (entry.Entity is InstitutionDataRetentionPolicy
                        && name == nameof(InstitutionDataRetentionPolicy.PolicyNotes));

                object? before = entry.State == EntityState.Added ? null : ToAuditValue(property.OriginalValue, sensitive);
                object? after = entry.State == EntityState.Deleted ? null : ToAuditValue(property.CurrentValue, sensitive);
                changes[name] = new { before, after };

                var candidate = JsonSerializer.Serialize(new { changes, truncated = false });
                if (candidate.Length > 1850)
                {
                    changes.Remove(name);
                    truncated = true;
                    break;
                }
            }

            var result = JsonSerializer.Serialize(new { changes, truncated });
            return result.Length <= 2000 ? result : "{\"changes\":{},\"truncated\":true}";
        }

        private static object? ToAuditValue(object? value, bool sensitive)
        {
            if (value is null) return null;
            if (sensitive) return "[redacted]";
            if (value is string text)
                return text.Length <= 80 ? text : text[..80] + "…";
            if (value is DateTime dateTime)
                return dateTime.ToString("O", System.Globalization.CultureInfo.InvariantCulture);
            if (value is DateTimeOffset dateTimeOffset)
                return dateTimeOffset.ToString("O", System.Globalization.CultureInfo.InvariantCulture);
            if (value is DateOnly dateOnly)
                return dateOnly.ToString("O", System.Globalization.CultureInfo.InvariantCulture);
            if (value is Guid guid) return guid.ToString("D");
            if (value.GetType().IsEnum) return value.ToString();
            if (value is bool or byte or short or int or long or float or double or decimal)
                return value;
            return value.ToString();
        }

        private static bool IsTenantScopedEntity(object entity)
            => IsAcademicEntity(entity) || entity is InstitutionNotification or InstitutionDocument or InstitutionDocumentAccessLog
                or InstitutionConversation or InstitutionConversationParticipant or InstitutionMessage;

        private static bool IsAcademicEntity(object entity)
            => entity is Student
                or Teacher
                or Course
                or AcademicPeriod
                or CourseSection
                or CourseSchedule
                or Enrollment
                or Attendance
                or Evaluation
                or Grade
                or InstitutionRole
                or InstitutionRolePermission
                or UserInstitutionRole
                or InstitutionInvitation
                or Campus
                or InstitutionEducationLevel
                or EducationGrade
                or InstitutionSubject
                or SubjectCatalogRequest
                or AttendanceSession
                or Guardian
                or StudentGuardian
                or EnrollmentHistory
                or StudentTransfer
                or InstitutionFinanceSettings
                or FeeConcept
                or StudentCharge
                or StudentChargeAdjustment
                or StudentPayment
                or PaymentAllocation
                or AuditLog
                or InstitutionDocument
                or InstitutionDocumentAccessLog
                or PrivacyRequest
                or InstitutionDataRetentionPolicy;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
            modelBuilder.Entity<EducationLevelDefinition>().HasData(
                new { Id = Guid.Parse("10000000-0000-0000-0000-000000000001"), Code = "INITIAL", DefaultName = "Inicial", SortOrder = 1, IsStandard = true },
                new { Id = Guid.Parse("10000000-0000-0000-0000-000000000002"), Code = "PRIMARY", DefaultName = "Primaria", SortOrder = 2, IsStandard = true },
                new { Id = Guid.Parse("10000000-0000-0000-0000-000000000003"), Code = "SECONDARY", DefaultName = "Secundaria", SortOrder = 3, IsStandard = true },
                new { Id = Guid.Parse("10000000-0000-0000-0000-000000000004"), Code = "TECHNICAL", DefaultName = "T\u00E9cnico", SortOrder = 4, IsStandard = true },
                new { Id = Guid.Parse("10000000-0000-0000-0000-000000000005"), Code = "HIGHER", DefaultName = "Superior", SortOrder = 5, IsStandard = true });

            modelBuilder.Entity<IdentityUser>()
                .HasIndex(user => user.NormalizedEmail)
                .IsUnique()
                .HasDatabaseName("EmailIndex")
                .HasFilter("[NormalizedEmail] IS NOT NULL");

            modelBuilder.Entity<UserInstitution>(entity =>
            {
                entity.Property(item => item.Status).HasConversion<string>().HasMaxLength(20);
                entity.Property(item => item.SuspendedAt);
                entity.Property(item => item.RevokedAt);
            });

            ApplyInstitutionQueryFilter<Student>(modelBuilder);
            ApplyInstitutionQueryFilter<Teacher>(modelBuilder);
            ApplyInstitutionQueryFilter<Course>(modelBuilder);
            ApplyInstitutionQueryFilter<AcademicPeriod>(modelBuilder);
            ApplyInstitutionQueryFilter<CourseSection>(modelBuilder);
            ApplyInstitutionQueryFilter<CourseSchedule>(modelBuilder);
            ApplyInstitutionQueryFilter<Enrollment>(modelBuilder);
            ApplyInstitutionQueryFilter<Attendance>(modelBuilder);
            ApplyInstitutionQueryFilter<Evaluation>(modelBuilder);
            ApplyInstitutionQueryFilter<Grade>(modelBuilder);
            ApplyInstitutionQueryFilter<InstitutionRole>(modelBuilder);
            ApplyInstitutionQueryFilter<InstitutionRolePermission>(modelBuilder);
            ApplyInstitutionQueryFilter<UserInstitutionRole>(modelBuilder);
            ApplyInstitutionQueryFilter<InstitutionInvitation>(modelBuilder);
            ApplyInstitutionQueryFilter<Campus>(modelBuilder);
            ApplyInstitutionQueryFilter<InstitutionEducationLevel>(modelBuilder);
            ApplyInstitutionQueryFilter<EducationGrade>(modelBuilder);
            ApplyInstitutionQueryFilter<InstitutionSubject>(modelBuilder);
            ApplyInstitutionQueryFilter<SubjectCatalogRequest>(modelBuilder);
            ApplyInstitutionQueryFilter<AttendanceSession>(modelBuilder);
            ApplyInstitutionQueryFilter<Guardian>(modelBuilder);
            ApplyInstitutionQueryFilter<StudentGuardian>(modelBuilder);
            ApplyInstitutionQueryFilter<EnrollmentHistory>(modelBuilder);
            ApplyInstitutionQueryFilter<StudentTransfer>(modelBuilder);
            ApplyInstitutionQueryFilter<AuditLog>(modelBuilder);
            ApplyInstitutionQueryFilter<InstitutionFinanceSettings>(modelBuilder);
            ApplyInstitutionQueryFilter<FeeConcept>(modelBuilder);
            ApplyInstitutionQueryFilter<StudentCharge>(modelBuilder);
            ApplyInstitutionQueryFilter<StudentChargeAdjustment>(modelBuilder);
            ApplyInstitutionQueryFilter<StudentPayment>(modelBuilder);
            ApplyInstitutionQueryFilter<PaymentAllocation>(modelBuilder);
            ApplyInstitutionQueryFilter<InstitutionNotification>(modelBuilder);
            ApplyInstitutionQueryFilter<InstitutionConversation>(modelBuilder);
            ApplyInstitutionQueryFilter<InstitutionConversationParticipant>(modelBuilder);
            ApplyInstitutionQueryFilter<InstitutionMessage>(modelBuilder);
            ApplyInstitutionQueryFilter<InstitutionDocument>(modelBuilder);
            ApplyInstitutionQueryFilter<InstitutionDocumentAccessLog>(modelBuilder);
            ApplyInstitutionQueryFilter<PrivacyRequest>(modelBuilder);
            ApplyInstitutionQueryFilter<InstitutionDataRetentionPolicy>(modelBuilder);
        }

        private void ApplyInstitutionQueryFilter<TEntity>(ModelBuilder modelBuilder)
            where TEntity : class
        {
            modelBuilder.Entity<TEntity>().HasQueryFilter(entity =>
                EF.Property<Guid>(entity, "InstitutionId") == CurrentInstitutionId);
        }
    }
}
