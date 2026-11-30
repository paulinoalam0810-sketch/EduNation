using System.Text.Encodings.Web;
using System.Text.Json;
using EduNation.Application.Abstractions.Persistence;
using EduNation.Application.Abstractions.Tenancy;
using EduNation.Application.Notifications;
using EduNation.Domain.Entities;
using EduNation.Domain.Entities.Finance;
using EduNation.Infrastructure.Persistence;
using EduNation.Infrastructure.Persistence.Entities;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EduNation.Infrastructure.Services;

public sealed class InstitutionNotificationService : IInstitutionNotificationService
{
    private readonly ApplicationDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly IDataProtector _emailProtector;
    private readonly ILogger<InstitutionNotificationService> _logger;

    public InstitutionNotificationService(
        ApplicationDbContext db,
        ITenantContext tenantContext,
        IDataProtector emailProtector,
        ILogger<InstitutionNotificationService> logger)
    {
        _db = db;
        _tenantContext = tenantContext;
        _emailProtector = emailProtector;
        _logger = logger;
    }

    public async Task<IReadOnlyList<InstitutionNotificationItem>> GetMineAsync(
        int take, bool unreadOnly, CancellationToken cancellationToken)
    {
        var (institutionId, userId) = RequireContext();
        var query = _db.InstitutionNotifications
            .AsNoTracking()
            .Where(item => item.InstitutionId == institutionId
                && item.RecipientUserId == userId);

        if (unreadOnly)
            query = query.Where(item => item.ReadAt == null);

        var limit = Math.Clamp(take, 1, 50);
        if (string.Equals(_db.Database.ProviderName, "Microsoft.EntityFrameworkCore.Sqlite", StringComparison.Ordinal))
        {
            var sqliteItems = await query.ToListAsync(cancellationToken);
            return sqliteItems
                .OrderByDescending(item => item.CreatedAt)
                .Take(limit)
                .Select(item => new InstitutionNotificationItem(
                    item.Id, item.Type, item.Title, item.Message,
                    item.ActionUrl, item.CreatedAt, item.ReadAt))
                .ToList();
        }

        return await query
            .OrderByDescending(item => item.CreatedAt)
            .Take(limit)
            .Select(item => new InstitutionNotificationItem(
                item.Id, item.Type, item.Title, item.Message,
                item.ActionUrl, item.CreatedAt, item.ReadAt))
            .ToListAsync(cancellationToken);
    }

    public async Task<int> GetUnreadCountAsync(CancellationToken cancellationToken)
    {
        var (institutionId, userId) = RequireContext();
        return await _db.InstitutionNotifications.CountAsync(
            item => item.InstitutionId == institutionId
                && item.RecipientUserId == userId
                && item.ReadAt == null,
            cancellationToken);
    }

    public async Task<bool> MarkReadAsync(Guid notificationId, CancellationToken cancellationToken)
    {
        var (institutionId, userId) = RequireContext();
        var notification = await _db.InstitutionNotifications.SingleOrDefaultAsync(
            item => item.Id == notificationId
                && item.InstitutionId == institutionId
                && item.RecipientUserId == userId,
            cancellationToken);

        if (notification is null)
            return false;

        notification.MarkRead(DateTimeOffset.UtcNow);
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<int> MarkAllReadAsync(CancellationToken cancellationToken)
    {
        var (institutionId, userId) = RequireContext();
        var now = DateTimeOffset.UtcNow;

        return await _db.InstitutionNotifications
            .Where(item => item.InstitutionId == institutionId
                && item.RecipientUserId == userId
                && item.ReadAt == null)
            .ExecuteUpdateAsync(update => update.SetProperty(item => item.ReadAt, now), cancellationToken);
    }

    public async Task<int> NotifyEvaluationPublishedAsync(Guid evaluationId, CancellationToken cancellationToken)
    {
        var evaluation = await _db.Evaluations.AsNoTracking()
            .Where(item => item.Id == evaluationId && item.IsPublished)
            .Select(item => new { item.Id, item.CourseSectionId, item.Name })
            .SingleOrDefaultAsync(cancellationToken);

        if (evaluation is null)
            return 0;

        var students = await (
            from enrollment in _db.Enrollments.AsNoTracking()
            join student in _db.Students.AsNoTracking()
                on new { enrollment.InstitutionId, enrollment.StudentId }
                equals new { student.InstitutionId, StudentId = student.Id }
            where enrollment.CourseSectionId == evaluation.CourseSectionId
                && enrollment.Status == EnrollmentStatus.Active
                && student.IsActive
            select new StudentInfo(student.Id, student.FirstName, student.LastName, student.Email))
            .ToListAsync(cancellationToken);

        if (students.Count == 0)
            return 0;

        var targets = await GetStudentAndGuardianTargetsAsync(students, cancellationToken);
        return await CreateNotificationsAsync(
            targets,
            "GradePublished",
            "Calificaciones publicadas",
            target => target.IsStudent
                ? $"Ya están disponibles tus calificaciones de {evaluation.Name}."
                : $"Ya están disponibles las calificaciones de {evaluation.Name} para {target.StudentName}.",
            "evaluation:" + evaluation.Id.ToString("N"),
            "/",
            cancellationToken);
    }

    public async Task<int> NotifyAttendanceRecordedAsync(Guid attendanceId, CancellationToken cancellationToken)
    {
        var attendance = await (
            from record in _db.Attendances.AsNoTracking()
            join enrollment in _db.Enrollments.AsNoTracking()
                on new { record.InstitutionId, record.EnrollmentId }
                equals new { enrollment.InstitutionId, EnrollmentId = enrollment.Id }
            join student in _db.Students.AsNoTracking()
                on new { enrollment.InstitutionId, enrollment.StudentId }
                equals new { student.InstitutionId, StudentId = student.Id }
            where record.Id == attendanceId
            select new
            {
                record.Id,
                record.Date,
                record.Status,
                Student = new StudentInfo(student.Id, student.FirstName, student.LastName, student.Email)
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (attendance is null)
            return 0;

        var targets = await GetStudentAndGuardianTargetsAsync([attendance.Student], cancellationToken);
        if (attendance.Status is AttendanceStatus.Absent or AttendanceStatus.Late)
        {
            var statusText = attendance.Status == AttendanceStatus.Absent ? "ausencia" : "tardanza";
            return await CreateNotificationsAsync(
                targets,
                "AttendanceAlert",
                "Aviso de asistencia",
                target => target.IsStudent
                    ? $"Tu asistencia del {attendance.Date:dd/MM/yyyy} fue registrada como {statusText}."
                    : $"Se registró una {statusText} para {target.StudentName} el {attendance.Date:dd/MM/yyyy}.",
                $"attendance:{attendance.Id:N}:{attendance.Status}",
                "/",
                cancellationToken);
        }

        var previousAlertPrefix = $"attendance:{attendance.Id:N}:";
        var hasPreviousAlert = await _db.InstitutionNotifications.AnyAsync(
            item => item.DeduplicationKey.StartsWith(previousAlertPrefix),
            cancellationToken);
        if (!hasPreviousAlert)
            return 0;

        await _db.InstitutionNotifications
            .Where(item => item.DeduplicationKey.StartsWith(previousAlertPrefix) && item.ReadAt == null)
            .ExecuteUpdateAsync(update => update.SetProperty(item => item.ReadAt, DateTimeOffset.UtcNow), cancellationToken);

        var correctedStatus = attendance.Status == AttendanceStatus.Present ? "presente" : "justificada";
        return await CreateNotificationsAsync(
            targets,
            "AttendanceUpdated",
            "Asistencia actualizada",
            target => target.IsStudent
                ? $"Tu asistencia del {attendance.Date:dd/MM/yyyy} fue actualizada a {correctedStatus}."
                : $"La asistencia de {target.StudentName} del {attendance.Date:dd/MM/yyyy} fue actualizada a {correctedStatus}.",
            $"attendance-correction:{attendance.Id:N}:{attendance.Status}",
            "/",
            cancellationToken);
    }

    public async Task<int> NotifyChargeCreatedAsync(Guid chargeId, CancellationToken cancellationToken)
    {
        var charge = await (
            from item in _db.StudentCharges.AsNoTracking()
            join student in _db.Students.AsNoTracking()
                on new { item.InstitutionId, item.StudentId }
                equals new { student.InstitutionId, StudentId = student.Id }
            where item.Id == chargeId
            select new
            {
                item.Id,
                item.Description,
                item.DueDate,
                Student = new StudentInfo(student.Id, student.FirstName, student.LastName, student.Email)
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (charge is null)
            return 0;

        var targets = await GetStudentAndGuardianTargetsAsync([charge.Student], cancellationToken);
        return await CreateNotificationsAsync(
            targets,
            "ChargeCreated",
            "Nuevo cargo académico",
            target => target.IsStudent
                ? $"Se registró un nuevo cargo: {charge.Description}. Fecha límite: {charge.DueDate:dd/MM/yyyy}."
                : $"Se registró un nuevo cargo para {target.StudentName}: {charge.Description}. Fecha límite: {charge.DueDate:dd/MM/yyyy}.",
            "charge:" + charge.Id.ToString("N"),
            "/",
            cancellationToken);
    }

    public async Task<int> NotifyPaymentRecordedAsync(Guid paymentId, CancellationToken cancellationToken)
    {
        var payment = await (
            from item in _db.StudentPayments.AsNoTracking()
            join student in _db.Students.AsNoTracking()
                on new { item.InstitutionId, item.StudentId }
                equals new { student.InstitutionId, StudentId = student.Id }
            where item.Id == paymentId
            select new
            {
                item.Id,
                item.ReceiptNumber,
                item.PaymentDate,
                Student = new StudentInfo(student.Id, student.FirstName, student.LastName, student.Email)
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (payment is null)
            return 0;

        var targets = await GetStudentAndGuardianTargetsAsync([payment.Student], cancellationToken);
        return await CreateNotificationsAsync(
            targets,
            "PaymentRecorded",
            "Pago registrado",
            target => target.IsStudent
                ? $"Se registró correctamente el pago {payment.ReceiptNumber} del {payment.PaymentDate:dd/MM/yyyy}."
                : $"Se registró el pago {payment.ReceiptNumber} del {payment.PaymentDate:dd/MM/yyyy} para {target.StudentName}.",
            "payment:" + payment.Id.ToString("N"),
            "/",
            cancellationToken);
    }

    private async Task<List<NotificationTarget>> GetStudentAndGuardianTargetsAsync(
        IReadOnlyCollection<StudentInfo> students,
        CancellationToken cancellationToken)
    {
        var targets = students
            .Where(student => !string.IsNullOrWhiteSpace(student.Email))
            .Select(student => new NotificationTarget(
                student.Id, student.FirstName + " " + student.LastName, student.Email, true))
            .ToList();

        if (students.Count == 0)
            return targets;

        var studentIds = students.Select(student => student.Id).Distinct().ToArray();
        var studentNames = students.ToDictionary(
            student => student.Id,
            student => student.FirstName + " " + student.LastName);
        var guardians = await (
            from link in _db.StudentGuardians.AsNoTracking()
            join guardian in _db.Guardians.AsNoTracking()
                on new { link.InstitutionId, link.GuardianId }
                equals new { guardian.InstitutionId, GuardianId = guardian.Id }
            where studentIds.Contains(link.StudentId)
                && link.IsApproved
                && guardian.IsActive
            select new { link.StudentId, guardian.Email })
            .ToListAsync(cancellationToken);

        targets.AddRange(guardians
            .Where(guardian => !string.IsNullOrWhiteSpace(guardian.Email))
            .Select(guardian => new NotificationTarget(
                guardian.StudentId,
                studentNames.GetValueOrDefault(guardian.StudentId, string.Empty),
                guardian.Email,
                false)));

        return targets;
    }

    private async Task<int> CreateNotificationsAsync(
        IReadOnlyCollection<NotificationTarget> targets,
        string type,
        string title,
        Func<NotificationTarget, string> messageFactory,
        string eventKey,
        string actionUrl,
        CancellationToken cancellationToken)
    {
        if (targets.Count == 0)
            return 0;

        var (institutionId, _) = RequireContext();
        var normalizedEmails = targets
            .Select(target => target.Email.Trim().ToUpperInvariant())
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        var activeMemberships = _db.UserInstitutions.AsNoTracking()
            .Where(membership => membership.InstitutionId == institutionId
                && membership.Status == MembershipStatus.Active);

        var users = await (
            from user in _db.Users.AsNoTracking()
            join membership in activeMemberships on user.Id equals membership.UserId
            where user.NormalizedEmail != null && normalizedEmails.Contains(user.NormalizedEmail)
            select new NotificationUser(user.Id, user.Email!, user.NormalizedEmail!, user.EmailConfirmed))
            .ToListAsync(cancellationToken);

        if (users.Count == 0)
            return 0;

        var usersByEmail = users.ToDictionary(user => user.NormalizedEmail, StringComparer.Ordinal);
        var recipients = new List<NotificationRecipient>();
        foreach (var target in targets)
        {
            var normalizedEmail = target.Email.Trim().ToUpperInvariant();
            if (usersByEmail.TryGetValue(normalizedEmail, out var user))
                recipients.Add(new NotificationRecipient(target, user));
        }

        if (recipients.Count == 0)
            return 0;

        var candidateKeys = recipients
            .Select(recipient => CreateDeduplicationKey(eventKey, recipient.Target))
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        var recipientIds = recipients.Select(recipient => recipient.User.UserId).Distinct().ToArray();

        var existing = await _db.InstitutionNotifications.AsNoTracking()
            .Where(item => item.InstitutionId == institutionId
                && recipientIds.Contains(item.RecipientUserId)
                && candidateKeys.Contains(item.DeduplicationKey))
            .Select(item => new { item.RecipientUserId, item.DeduplicationKey })
            .ToListAsync(cancellationToken);
        var existingKeys = existing
            .Select(item => item.RecipientUserId + ":" + item.DeduplicationKey)
            .ToHashSet(StringComparer.Ordinal);

        var nowUtc = DateTime.UtcNow;
        var created = 0;

        foreach (var recipient in recipients)
        {
            var deduplicationKey = CreateDeduplicationKey(eventKey, recipient.Target);
            var uniqueKey = recipient.User.UserId + ":" + deduplicationKey;
            if (!existingKeys.Add(uniqueKey))
                continue;

            var message = messageFactory(recipient.Target);
            var notification = new InstitutionNotification(
                institutionId,
                recipient.User.UserId,
                type,
                title,
                message,
                actionUrl,
                deduplicationKey);

            _db.InstitutionNotifications.Add(notification);

            if (recipient.User.EmailConfirmed)
            {
                var payload = new EmailPayload(
                    "EduNation · " + title,
                    $"<main><h2>{HtmlEncoder.Default.Encode(title)}</h2><p>{HtmlEncoder.Default.Encode(message)}</p><p>EduNation</p></main>");
                var protectedPayload = _emailProtector.Protect(JsonSerializer.Serialize(payload));
                _db.EmailOutboxMessages.Add(new EmailOutboxMessage(
                    institutionId,
                    notification.Id,
                    recipient.User.Email,
                    protectedPayload,
                    nowUtc,
                    nowUtc.AddDays(30)));
            }

            created++;
        }

        if (created > 0)
        {
            try
            {
                await _db.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException exception)
            {
                _logger.LogWarning(exception,
                    "Notification dispatch for event {EventKey} could not be committed. The event remains available for retry.",
                    eventKey);
                throw;
            }
        }

        return created;
    }

    private static string CreateDeduplicationKey(string eventKey, NotificationTarget target)
        => $"{eventKey}:{target.StudentId:N}:{(target.IsStudent ? "student" : "guardian")}";

    private (Guid InstitutionId, string UserId) RequireContext()
    {
        if (_tenantContext.InstitutionId is not Guid institutionId || institutionId == Guid.Empty)
            throw new InvalidOperationException("An active institution is required for notifications.");
        if (string.IsNullOrWhiteSpace(_tenantContext.UserId))
            throw new UnauthorizedAccessException("An authenticated user is required for notifications.");

        return (institutionId, _tenantContext.UserId);
    }

    private sealed record StudentInfo(Guid Id, string FirstName, string LastName, string Email);
    private sealed record NotificationTarget(Guid StudentId, string StudentName, string Email, bool IsStudent);
    private sealed record NotificationUser(string UserId, string Email, string NormalizedEmail, bool EmailConfirmed);
    private sealed record NotificationRecipient(NotificationTarget Target, NotificationUser User);
    private sealed record EmailPayload(string Subject, string HtmlBody);
}
