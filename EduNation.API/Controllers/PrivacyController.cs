using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using EduNation.Application.Abstractions.Tenancy;
using EduNation.Domain.Entities;
using EduNation.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace EduNation.API.Controllers;

[ApiController]
[Route("api/privacy")]
[Authorize]
public sealed class PrivacyController : ControllerBase
{
    private readonly IAuthorizationService _authorization;
    private readonly ApplicationDbContext _db;
    private readonly UserManager<IdentityUser> _users;
    private readonly ITenantContext _tenant;

    public PrivacyController(ApplicationDbContext db, UserManager<IdentityUser> users, ITenantContext tenant,
        IAuthorizationService authorization)
    {
        _authorization = authorization;
        _db = db;
        _users = users;
        _tenant = tenant;
    }

    [HttpGet("export")]
    [EnableRateLimiting("privacy-export")]
    public async Task<IActionResult> ExportMyData(CancellationToken ct)
    {
        if (!TryGetScope(out var userId, out var institutionId)) return Unauthorized();
        var user = await _users.FindByIdAsync(userId);
        if (user is null) return NotFound();

        var membership = await _db.UserInstitutions.AsNoTracking()
            .Where(x => x.UserId == userId && x.InstitutionId == institutionId && x.Status == MembershipStatus.Active)
            .Select(x => new { x.InstitutionId, x.Role, x.AccountType, Status = x.Status.ToString(), x.CreatedAt })
            .SingleOrDefaultAsync(ct);
        if (membership is null) return Forbid();

        var institution = await _db.Institutions.AsNoTracking()
            .Where(x => x.Id == institutionId)
            .Select(x => new { x.Id, x.Name, x.Code })
            .SingleOrDefaultAsync(ct);

        var normalizedEmail = user.Email?.Trim().ToLowerInvariant();
        var student = normalizedEmail is null ? null : await _db.Students.AsNoTracking()
            .Where(x => x.InstitutionId == institutionId && x.Email == normalizedEmail)
            .Select(x => new { x.Id, x.FirstName, x.LastName, x.Email, x.DateOfBirth, x.CreatedAt, x.IsActive, x.CampusId })
            .SingleOrDefaultAsync(ct);
        var teacher = normalizedEmail is null ? null : await _db.Teachers.AsNoTracking()
            .Where(x => x.InstitutionId == institutionId && x.Email == normalizedEmail)
            .Select(x => new { x.Id, x.FirstName, x.LastName, x.Email, x.PhoneNumber, x.CreatedAt, x.IsActive })
            .SingleOrDefaultAsync(ct);

        var studentIds = student is null ? new List<Guid>() : new List<Guid> { student.Id };
        var enrollments = await _db.Enrollments.AsNoTracking().Where(x => x.InstitutionId == institutionId && studentIds.Contains(x.StudentId))
            .Select(x => new { x.Id, x.StudentId, x.CourseSectionId, x.Status, x.EnrolledAt }).ToListAsync(ct);
        var enrollmentIds = enrollments.Select(x => x.Id).ToList();
        var attendance = await _db.Attendances.AsNoTracking().Where(x => x.InstitutionId == institutionId && enrollmentIds.Contains(x.EnrollmentId))
            .Select(x => new { x.Id, x.EnrollmentId, x.AttendanceSessionId, x.Date, x.Status }).ToListAsync(ct);
        var grades = await _db.Grades.AsNoTracking().Where(x => x.InstitutionId == institutionId && enrollmentIds.Contains(x.EnrollmentId))
            .Select(x => new { x.Id, x.EnrollmentId, x.EvaluationId, x.Score, x.Comments, x.CreatedAt }).ToListAsync(ct);
        var guardian = normalizedEmail is null ? null : await _db.Guardians.AsNoTracking()
            .Where(x => x.InstitutionId == institutionId && x.Email == normalizedEmail)
            .Select(x => new { x.Id, x.FirstName, x.LastName, x.Email, x.PhoneNumber, x.CreatedAt, x.IsActive })
            .SingleOrDefaultAsync(ct);
        var guardianIds = guardian is null ? new List<Guid>() : new List<Guid> { guardian.Id };
        var guardianRelationships = guardianIds.Count == 0
            ? new List<object>()
            : (await _db.StudentGuardians.AsNoTracking()
                .Where(x => x.InstitutionId == institutionId && guardianIds.Contains(x.GuardianId))
                .Select(x => new { x.Id, x.GuardianId, x.StudentId, x.Relationship, x.IsPrimary, x.IsApproved, x.CreatedAt })
                .ToListAsync(ct))
                .Cast<object>().ToList();

        var charges = await _db.StudentCharges.AsNoTracking()
            .Where(x => x.InstitutionId == institutionId && studentIds.Contains(x.StudentId))
            .Select(x => new { x.Id, x.StudentId, x.FeeConceptId, x.AcademicPeriodId, x.Description,
                x.CurrencyCode, x.Amount, x.AdjustedAmount, x.PaidAmount, x.Balance, x.DueDate, x.Status, x.CreatedAt })
            .ToListAsync(ct);
        var chargeIds = charges.Select(x => x.Id).ToList();
        var adjustments = await _db.StudentChargeAdjustments.AsNoTracking()
            .Where(x => x.InstitutionId == institutionId && chargeIds.Contains(x.StudentChargeId))
            .Select(x => new { x.Id, x.StudentChargeId, x.Type, x.Amount, x.Reason, x.CreatedAt })
            .ToListAsync(ct);
        var payments = await _db.StudentPayments.AsNoTracking()
            .Where(x => x.InstitutionId == institutionId && studentIds.Contains(x.StudentId))
            .Select(x => new { x.Id, x.StudentId, x.ReceiptNumber, x.PaymentDate, x.Amount,
                x.CurrencyCode, x.Method, x.Reference, x.Notes, x.CreatedAt })
            .ToListAsync(ct);
        var paymentIds = payments.Select(x => x.Id).ToList();
        var allocations = await _db.PaymentAllocations.AsNoTracking()
            .Where(x => x.InstitutionId == institutionId && paymentIds.Contains(x.StudentPaymentId))
            .Select(x => new { x.Id, x.StudentPaymentId, x.StudentChargeId, x.Amount, x.CreatedAt })
            .ToListAsync(ct);
        var notifications = await _db.InstitutionNotifications.AsNoTracking()
            .Where(x => x.InstitutionId == institutionId && x.RecipientUserId == userId)
            .Select(x => new { x.Id, x.Type, x.Title, x.Message, x.ActionUrl, x.CreatedAt, x.ReadAt })
            .ToListAsync(ct);
        var auditEntries = await _db.AuditLogs.AsNoTracking()
            .Where(x => x.InstitutionId == institutionId && x.ActorUserId == userId)
            .Select(x => new { x.EntityType, x.EntityId, x.Action, x.ChangedFields, x.OccurredAt })
            .ToListAsync(ct);
        var auditActivity = auditEntries
            .OrderByDescending(x => x.OccurredAt)
            .Select(x => new
            {
                x.EntityType,
                x.EntityId,
                x.Action,
                ChangedFields = RedactHistoricalPersonalNames(x.EntityType, x.ChangedFields),
                x.OccurredAt
            })
            .ToList();

        var documents = await _db.InstitutionDocuments.AsNoTracking()
            .Where(x => x.InstitutionId == institutionId && (x.UploadedByUserId == userId
                || (student != null && x.StudentId == student.Id)
                || (teacher != null && x.TeacherId == teacher.Id)
                || (guardian != null && x.StudentId.HasValue
                    && _db.StudentGuardians.Any(link => link.InstitutionId == institutionId
                        && link.GuardianId == guardian.Id && link.StudentId == x.StudentId.Value && link.IsApproved))))
            .Select(x => new { x.Id, x.Category, x.OriginalFileName, x.ContentType, x.Length, x.CreatedAt, x.DeletedAt })
            .ToListAsync(ct);

        var export = new
        {
            ExportedAt = DateTimeOffset.UtcNow,
            Scope = "Active institution only",
            Account = new { user.Id, user.UserName, user.Email, user.EmailConfirmed, user.PhoneNumber, user.PhoneNumberConfirmed, user.TwoFactorEnabled },
            Institution = institution,
            Membership = membership,
            StudentProfile = student,
            TeacherProfile = teacher,
            GuardianProfile = guardian,
            GuardianRelationships = guardianRelationships,
            AcademicRecords = new { Enrollments = enrollments, Attendance = attendance, Grades = grades },
            FinancialRecords = new { Charges = charges, Adjustments = adjustments, Payments = payments, Allocations = allocations },
            Notifications = notifications,
            AuditActivity = auditActivity,
            DocumentMetadata = documents,
            Limitations = new[] { "This export includes account and linked records in the active institution, including academic and financial records for a matching student profile.", "Guardian relationship metadata and documents shared with linked students are included, but the linked students' academic and financial records are not disclosed to the guardian.", "Document file contents and records held by other institutions are not included. Request those separately from each institution." }
        };

        var json = JsonSerializer.Serialize(export, new JsonSerializerOptions(JsonSerializerDefaults.Web) { WriteIndented = true });
        Response.Headers.CacheControl = "no-store";
        return File(Encoding.UTF8.GetBytes(json), "application/json", $"edunation-data-export-{DateTime.UtcNow:yyyyMMdd}.json");
    }

    [HttpPost("requests")]
    public async Task<IActionResult> CreateRequest(CreatePrivacyRequestDto dto, CancellationToken ct)
    {
        if (!TryGetScope(out var userId, out var institutionId)) return Unauthorized();
        if (!Enum.TryParse<PrivacyRequestType>(dto.Type, true, out var type) || !Enum.IsDefined(type))
            return BadRequest(new { message = "Type must be DataAccess or Erasure." });
        var hasMembership = await _db.UserInstitutions.AnyAsync(x => x.UserId == userId && x.InstitutionId == institutionId
            && x.Status == MembershipStatus.Active, ct);
        if (!hasMembership) return Forbid();

        var activeRequest = await _db.PrivacyRequests.AnyAsync(x => x.InstitutionId == institutionId
            && x.RequesterUserId == userId
            && (x.Status == PrivacyRequestStatus.Pending || x.Status == PrivacyRequestStatus.InReview || x.Status == PrivacyRequestStatus.Approved), ct);
        if (activeRequest) return Conflict(new { message = "You already have an open privacy request for this institution." });

        var request = new PrivacyRequest(institutionId, userId, type, dto.Description);
        _db.PrivacyRequests.Add(request);
        await _db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(GetMyRequests), new { id = request.Id }, ToResponse(request));
    }

    [HttpGet("requests")]
    public async Task<IActionResult> GetMyRequests(CancellationToken ct)
    {
        if (!TryGetScope(out var userId, out _)) return Unauthorized();
        var requests = await _db.PrivacyRequests.AsNoTracking()
            .Where(x => x.RequesterUserId == userId)
            .ToListAsync(ct);
        return Ok(requests.OrderByDescending(x => x.RequestedAt).Select(ToResponse));
    }

    [HttpDelete("requests/{id:guid}")]
    public async Task<IActionResult> CancelRequest(Guid id, CancellationToken ct)
    {
        if (!TryGetScope(out var userId, out _)) return Unauthorized();
        var request = await _db.PrivacyRequests.SingleOrDefaultAsync(x => x.Id == id && x.RequesterUserId == userId, ct);
        if (request is null) return NotFound();
        try { request.Cancel(userId); }
        catch (InvalidOperationException ex) { return Conflict(new { message = ex.Message }); }
        catch (UnauthorizedAccessException) { return Forbid(); }
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    [HttpGet("requests/institution")]
    [Authorize]
    public async Task<IActionResult> GetInstitutionRequests([FromQuery] string? status, CancellationToken ct)
    {
        if (!TryGetScope(out var managerId, out var institutionId)) return Unauthorized();
        if (!await HasPrivacyManagementPermissionAsync()) return Forbid();
        var query = _db.PrivacyRequests.AsNoTracking().Where(x => x.InstitutionId == institutionId);
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!Enum.TryParse<PrivacyRequestStatus>(status, true, out var parsed)) return BadRequest(new { message = "Invalid status." });
            query = query.Where(x => x.Status == parsed);
        }
        var requests = await query.ToListAsync(ct);
        return Ok(requests.OrderBy(x => x.RequestedAt).Select(x => new { x.Id, x.RequesterUserId, Type = x.Type.ToString(), Status = x.Status.ToString(),
            x.Description, x.RequestedAt, x.ReviewedAt, x.ReviewedByUserId, x.ResolutionNote }));
    }

    [HttpPut("requests/{id:guid}/review")]
    [Authorize]
    public async Task<IActionResult> ReviewRequest(Guid id, ReviewPrivacyRequestDto dto, CancellationToken ct)
    {
        if (!TryGetScope(out var reviewerId, out var institutionId)) return Unauthorized();
        if (!await HasPrivacyManagementPermissionAsync()) return Forbid();
        if (!Enum.TryParse<PrivacyRequestStatus>(dto.Status, true, out var status) || !Enum.IsDefined(status))
            return BadRequest(new { message = "Invalid request status." });
        var request = await _db.PrivacyRequests.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (request is null) return NotFound();
        try { request.Review(reviewerId, status, dto.Note ?? string.Empty); }
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
        catch (InvalidOperationException ex) { return Conflict(new { message = ex.Message }); }
        await _db.SaveChangesAsync(ct);
        return Ok(ToResponse(request));
    }

    [HttpGet("retention-policy")]
    [Authorize]
    public async Task<IActionResult> GetRetentionPolicy(CancellationToken ct)
    {
        if (!TryGetScope(out var managerId, out var institutionId)) return Unauthorized();
        if (!await HasPrivacyManagementPermissionAsync()) return Forbid();
        var policy = await _db.InstitutionDataRetentionPolicies.AsNoTracking().SingleOrDefaultAsync(x => x.InstitutionId == institutionId, ct);
        return policy is null ? NoContent() : Ok(ToResponse(policy));
    }

    [HttpPut("retention-policy")]
    [Authorize]
    public async Task<IActionResult> UpdateRetentionPolicy(UpdateRetentionPolicyDto dto, CancellationToken ct)
    {
        if (!TryGetScope(out var userId, out var institutionId)) return Unauthorized();
        if (!await HasPrivacyManagementPermissionAsync()) return Forbid();
        var policy = await _db.InstitutionDataRetentionPolicies.SingleOrDefaultAsync(x => x.InstitutionId == institutionId, ct);
        if (policy is null)
        {
            policy = new InstitutionDataRetentionPolicy(institutionId, userId);
            _db.InstitutionDataRetentionPolicies.Add(policy);
        }
        try
        {
            policy.Update(dto.AcademicRecordsRetentionYears, dto.FinancialRecordsRetentionYears,
                dto.DocumentRetentionYears, dto.InactiveAccountRetentionDays, dto.PolicyNotes, userId);
        }
        catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
        await _db.SaveChangesAsync(ct);
        return Ok(ToResponse(policy));
    }

    private static string RedactHistoricalPersonalNames(string entityType, string changedFields)
    {
        if (entityType is not ("Student" or "Teacher" or "Guardian"))
            return changedFields;

        try
        {
            if (JsonNode.Parse(changedFields) is not JsonObject root
                || root["changes"] is not JsonObject changes)
                return "{\"changes\":{},\"truncated\":true}";

            foreach (var propertyName in new[] { "FirstName", "LastName" })
            {
                if (changes.ContainsKey(propertyName))
                {
                    changes[propertyName] = new JsonObject
                    {
                        ["before"] = "[redacted]",
                        ["after"] = "[redacted]"
                    };
                }
            }

            return root.ToJsonString();
        }
        catch (JsonException)
        {
            return "{\"changes\":{},\"truncated\":true}";
        }
    }

    private async Task<bool> HasPrivacyManagementPermissionAsync()
        => (await _authorization.AuthorizeAsync(User, "Permission:privacy.manage")).Succeeded;

    private bool TryGetScope(out string userId, out Guid institutionId)
    {
        userId = _tenant.UserId ?? User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        institutionId = _tenant.InstitutionId ?? Guid.Empty;
        return !string.IsNullOrWhiteSpace(userId) && institutionId != Guid.Empty;
    }

    private static PrivacyRequestResponse ToResponse(PrivacyRequest request) =>
        new(request.Id, request.Type.ToString(), request.Status.ToString(), request.Description,
            request.RequestedAt, request.ReviewedAt, request.ResolutionNote);

    private static RetentionPolicyResponse ToResponse(InstitutionDataRetentionPolicy policy) =>
        new(policy.InstitutionId, policy.AcademicRecordsRetentionYears, policy.FinancialRecordsRetentionYears,
            policy.DocumentRetentionYears, policy.InactiveAccountRetentionDays, policy.PolicyNotes,
            policy.UpdatedByUserId, policy.UpdatedAt);
}

public sealed record CreatePrivacyRequestDto(string Type, string? Description);
public sealed record ReviewPrivacyRequestDto(string Status, string? Note);
public sealed record UpdateRetentionPolicyDto(int? AcademicRecordsRetentionYears, int? FinancialRecordsRetentionYears,
    int? DocumentRetentionYears, int? InactiveAccountRetentionDays, string? PolicyNotes);
public sealed record PrivacyRequestResponse(Guid Id, string Type, string Status, string? Description,
    DateTimeOffset RequestedAt, DateTimeOffset? ReviewedAt, string? ResolutionNote);
public sealed record RetentionPolicyResponse(Guid InstitutionId, int? AcademicRecordsRetentionYears,
    int? FinancialRecordsRetentionYears, int? DocumentRetentionYears, int? InactiveAccountRetentionDays,
    string? PolicyNotes, string UpdatedByUserId, DateTimeOffset UpdatedAt);
