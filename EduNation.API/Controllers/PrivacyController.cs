using System.Security.Claims;
using System.Text;
using System.Text.Json;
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
    private readonly ApplicationDbContext _db;
    private readonly UserManager<IdentityUser> _users;
    private readonly ITenantContext _tenant;

    public PrivacyController(ApplicationDbContext db, UserManager<IdentityUser> users, ITenantContext tenant)
    {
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
            .Select(x => new { x.InstitutionId, x.Role, Status = x.Status.ToString(), x.CreatedAt })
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
        var documents = await _db.InstitutionDocuments.AsNoTracking()
            .Where(x => x.InstitutionId == institutionId && (x.UploadedByUserId == userId
                || (student != null && x.StudentId == student.Id)
                || (teacher != null && x.TeacherId == teacher.Id)))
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
            AcademicRecords = new { Enrollments = enrollments, Attendance = attendance, Grades = grades },
            DocumentMetadata = documents,
            Limitations = new[] { "This export includes account and linked records in the active institution.", "Document file contents and records held by other institutions are not included. Request those separately from each institution." }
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
        if (!await IsInstitutionAdministratorAsync(managerId, institutionId, ct)) return Forbid();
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
        if (!await IsInstitutionAdministratorAsync(reviewerId, institutionId, ct)) return Forbid();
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
        if (!await IsInstitutionAdministratorAsync(managerId, institutionId, ct)) return Forbid();
        var policy = await _db.InstitutionDataRetentionPolicies.AsNoTracking().SingleOrDefaultAsync(x => x.InstitutionId == institutionId, ct);
        return policy is null ? NoContent() : Ok(ToResponse(policy));
    }

    [HttpPut("retention-policy")]
    [Authorize]
    public async Task<IActionResult> UpdateRetentionPolicy(UpdateRetentionPolicyDto dto, CancellationToken ct)
    {
        if (!TryGetScope(out var userId, out var institutionId)) return Unauthorized();
        if (!await IsInstitutionAdministratorAsync(userId, institutionId, ct)) return Forbid();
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

    private async Task<bool> IsInstitutionAdministratorAsync(string userId, Guid institutionId, CancellationToken ct)
    {
        var activeMembership = await _db.UserInstitutions.IgnoreQueryFilters().AnyAsync(x =>
            x.UserId == userId && x.InstitutionId == institutionId && x.Status == MembershipStatus.Active, ct);
        if (!activeMembership) return false;

        return User.Claims.Any(claim =>
            (claim.Type == ClaimTypes.Role || claim.Type == "role" || claim.Type == "roles")
            && (string.Equals(claim.Value, "Owner", StringComparison.OrdinalIgnoreCase)
                || string.Equals(claim.Value, "Admin", StringComparison.OrdinalIgnoreCase)));
    }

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
