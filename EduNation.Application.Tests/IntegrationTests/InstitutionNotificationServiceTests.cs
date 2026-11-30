using EduNation.Application.Abstractions.Tenancy;
using EduNation.Domain.Entities;
using EduNation.Infrastructure.Persistence;
using EduNation.Infrastructure.Services;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace EduNation.Application.Tests.IntegrationTests;

public sealed class InstitutionNotificationServiceTests
{
    [Fact]
    public async Task PublishedEvaluation_NotifiesEnrolledStudentAndApprovedGuardian_AndIsIdempotent()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var institutionId = Guid.NewGuid();
        const string administratorUserId = "administrator-user";
        const string studentUserId = "student-user";
        const string guardianUserId = "guardian-user";
        const string unapprovedGuardianUserId = "unapproved-guardian-user";

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(connection)
            .Options;
        var tenant = new TestTenantContext(institutionId, administratorUserId);

        await using var db = new ApplicationDbContext(options, tenant);
        await db.Database.EnsureCreatedAsync();

        var administrator = CreateUser(administratorUserId, "admin@notifications.test");
        var studentUser = CreateUser(studentUserId, "student@notifications.test");
        var guardianUser = CreateUser(guardianUserId, "guardian@notifications.test");
        var unapprovedGuardianUser = CreateUser(unapprovedGuardianUserId, "other-guardian@notifications.test");

        var student = new Student("Lucía", "García", "student@notifications.test", new DateOnly(2010, 5, 1));
        var guardian = new Guardian("María", "García", "guardian@notifications.test");
        var unapprovedGuardian = new Guardian("Carlos", "García", "other-guardian@notifications.test");
        var approvedLink = new StudentGuardian(student.Id, guardian.Id, "Madre", isPrimary: true);
        approvedLink.Approve();
        var unapprovedLink = new StudentGuardian(student.Id, unapprovedGuardian.Id, "Tío");

        var course = new Course("MAT-01", "Matemáticas", null, 4);
        var period = new AcademicPeriod("2026-2027", "2026-2027",
            new DateOnly(2026, 9, 1), new DateOnly(2027, 6, 30));
        var catalogSubject = new SubjectCatalogItem("MATH", "Matemáticas");
        var institutionSubject = new InstitutionSubject(catalogSubject.Id, "Matemáticas");
        var section = new CourseSection(course.Id, period.Id, null, "A", "Grupo A", 30);
        section.AssignInstitutionSubject(institutionSubject.Id);
        var enrollment = new Enrollment(student.Id, section.Id);
        var evaluation = new Evaluation(section.Id, "Examen parcial", null, 100, 25, new DateOnly(2026, 11, 20));
        evaluation.Publish();

        db.Users.AddRange(administrator, studentUser, guardianUser, unapprovedGuardianUser);
        db.UserInstitutions.AddRange(
            new UserInstitution(administratorUserId, institutionId, "Admin"),
            new UserInstitution(studentUserId, institutionId, "Student"),
            new UserInstitution(guardianUserId, institutionId, "Guardian"),
            new UserInstitution(unapprovedGuardianUserId, institutionId, "Guardian"));
        db.Institutions.Add(new Institution(institutionId, "Notifications test", "NOTIFY-TEST"));
        db.Students.Add(student);
        db.Guardians.AddRange(guardian, unapprovedGuardian);
        db.StudentGuardians.AddRange(approvedLink, unapprovedLink);
        db.AddRange(course, period, catalogSubject, institutionSubject, section, enrollment, evaluation);
        await db.SaveChangesAsync();

        var protector = new EphemeralDataProtectionProvider().CreateProtector("EduNation.NotificationTests");
        var service = new InstitutionNotificationService(
            db, tenant, protector, NullLogger<InstitutionNotificationService>.Instance);

        var created = await service.NotifyEvaluationPublishedAsync(evaluation.Id, CancellationToken.None);
        var duplicate = await service.NotifyEvaluationPublishedAsync(evaluation.Id, CancellationToken.None);

        Assert.Equal(2, created);
        Assert.Equal(0, duplicate);
        Assert.Equal(2, await db.InstitutionNotifications.CountAsync());
        Assert.Equal(2, await db.EmailOutboxMessages.CountAsync());

        await using var studentDb = new ApplicationDbContext(
            options, new TestTenantContext(institutionId, studentUserId));
        var studentService = new InstitutionNotificationService(
            studentDb, new TestTenantContext(institutionId, studentUserId),
            protector, NullLogger<InstitutionNotificationService>.Instance);
        var studentNotifications = await studentService.GetMineAsync(20, unreadOnly: true, CancellationToken.None);
        Assert.Single(studentNotifications);
        Assert.Contains("tus calificaciones", studentNotifications[0].Message);
        Assert.Equal(1, await studentService.GetUnreadCountAsync(CancellationToken.None));

        Assert.True(await studentService.MarkReadAsync(studentNotifications[0].Id, CancellationToken.None));
        Assert.Equal(0, await studentService.GetUnreadCountAsync(CancellationToken.None));

        await using var guardianDb = new ApplicationDbContext(
            options, new TestTenantContext(institutionId, guardianUserId));
        var guardianService = new InstitutionNotificationService(
            guardianDb, new TestTenantContext(institutionId, guardianUserId),
            protector, NullLogger<InstitutionNotificationService>.Instance);
        var guardianNotifications = await guardianService.GetMineAsync(20, unreadOnly: false, CancellationToken.None);
        Assert.Single(guardianNotifications);
        Assert.Contains("Lucía García", guardianNotifications[0].Message);

        await using var unapprovedDb = new ApplicationDbContext(
            options, new TestTenantContext(institutionId, unapprovedGuardianUserId));
        var unapprovedService = new InstitutionNotificationService(
            unapprovedDb, new TestTenantContext(institutionId, unapprovedGuardianUserId),
            protector, NullLogger<InstitutionNotificationService>.Instance);
        Assert.Empty(await unapprovedService.GetMineAsync(20, unreadOnly: false, CancellationToken.None));
    }

    [Fact]
    public async Task MarkAllRead_OnlyUpdatesNotificationsForCurrentRecipient()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var institutionId = Guid.NewGuid();
        var userId = "recipient-user";
        var otherUserId = "other-recipient-user";
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(connection).Options;
        var tenant = new TestTenantContext(institutionId, userId);

        await using var db = new ApplicationDbContext(options, tenant);
        await db.Database.EnsureCreatedAsync();

        db.Institutions.Add(new Institution(institutionId, "Read test", "READ-TEST"));
        db.Users.AddRange(CreateUser(userId, "recipient@notifications.test"), CreateUser(otherUserId, "other@notifications.test"));
        db.UserInstitutions.AddRange(
            new UserInstitution(userId, institutionId, "Student"),
            new UserInstitution(otherUserId, institutionId, "Student"));
        db.InstitutionNotifications.AddRange(
            new InstitutionNotification(institutionId, userId, "General", "First", "First message", "/", "first"),
            new InstitutionNotification(institutionId, userId, "General", "Second", "Second message", "/", "second"),
            new InstitutionNotification(institutionId, otherUserId, "General", "Other", "Other message", "/", "other"));
        await db.SaveChangesAsync();

        var service = new InstitutionNotificationService(
            db, tenant,
            new EphemeralDataProtectionProvider().CreateProtector("EduNation.NotificationTests"),
            NullLogger<InstitutionNotificationService>.Instance);

        var updated = await service.MarkAllReadAsync(CancellationToken.None);

        Assert.Equal(2, updated);
        Assert.Equal(0, await service.GetUnreadCountAsync(CancellationToken.None));
        Assert.Equal(1, await db.InstitutionNotifications.CountAsync(item =>
            item.RecipientUserId == otherUserId && item.ReadAt == null));
    }

    private static IdentityUser CreateUser(string id, string email)
        => new()
        {
            Id = id,
            UserName = email,
            NormalizedUserName = email.ToUpperInvariant(),
            Email = email,
            NormalizedEmail = email.ToUpperInvariant(),
            EmailConfirmed = true,
            SecurityStamp = Guid.NewGuid().ToString("N")
        };

    private sealed class TestTenantContext(Guid institutionId, string userId) : ITenantContext
    {
        public Guid? InstitutionId { get; } = institutionId;
        public string? UserId { get; } = userId;
        public bool IsSuperAdmin => false;
        public IReadOnlyCollection<Guid> AllowedInstitutionIds { get; } = [institutionId];
    }
}
