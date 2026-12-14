using EduNation.API.Security;
using EduNation.Application.Abstractions.Persistence;
using EduNation.Application.Abstractions.Tenancy;
using EduNation.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EduNation.API.Controllers;

[ApiController]
[Route("api/institutions/{institutionId:guid}/roles")]
[Authorize]
public sealed class InstitutionRolesController : ControllerBase
{
    private static readonly string[] ProtectedOwnerPermissions =
    [
        "institution.members.read",
        "institution.members.manage",
        "institution.settings.manage",
        "roles.read",
        "roles.manage",
        "audit.read",
        "documents.read",
        "documents.manage",
        "privacy.manage",
        "messages.read",
        "messages.send"
    ];

    private static readonly HashSet<string> LearnerRestrictedPermissions = new(StringComparer.Ordinal)
    {
        "students.read", "students.manage", "teachers.read", "teachers.manage",
        "courses.read", "courses.manage", "enrollments.read", "enrollments.manage",
        "attendance.read", "attendance.manage", "grades.read", "grades.manage",
        "academic-periods.read", "academic-periods.manage", "finance.read",
        "finance.settings.manage", "finance.charges.manage", "finance.payments.record",
        "finance.adjustments.approve", "institution.settings.manage", "institution.members.read",
        "institution.members.manage", "roles.read", "roles.manage", "audit.read",
        "documents.read", "documents.manage", "privacy.manage", "messages.read", "messages.send"
    };

    private static readonly HashSet<string> TeacherRestrictedPermissions = new(StringComparer.Ordinal)
    {
        "students.read", "students.manage", "teachers.read", "teachers.manage",
        "courses.manage", "enrollments.read", "enrollments.manage", "attendance.read", "attendance.manage",
        "grades.read", "grades.manage", "academic-periods.read", "academic-periods.manage",
        "finance.read", "finance.settings.manage", "finance.charges.manage", "finance.payments.record",
        "finance.adjustments.approve", "institution.settings.manage", "institution.members.read",
        "institution.members.manage", "roles.read", "roles.manage", "audit.read",
        "documents.read", "documents.manage", "privacy.manage"
    };

    private readonly IInstitutionRoleRepository _repository;
    private readonly ITenantContext _tenantContext;

    public InstitutionRolesController(IInstitutionRoleRepository repository, ITenantContext tenantContext)
    {
        _repository = repository;
        _tenantContext = tenantContext;
    }

    [HttpGet("~/api/institutions/{institutionId:guid}/permissions")]
    [Authorize(Policy = "Permission:roles.read")]
    public async Task<IActionResult> GetPermissionCatalog(Guid institutionId, CancellationToken cancellationToken)
    {
        if (!HasInstitutionScope(institutionId)) return Forbid();
        var permissions = (await _repository.GetPermissionCatalogAsync(cancellationToken))
            .Select(permission => new
            {
                permission.Code,
                permission.Name,
                permission.Category,
                permission.Description
            });
        return Ok(permissions);
    }

    [HttpGet]
    [Authorize(Policy = "Permission:roles.read")]
    public async Task<IActionResult> GetRoles(Guid institutionId, CancellationToken cancellationToken)
    {
        if (!HasInstitutionScope(institutionId)) return Forbid();

        var roles = (await _repository.GetActiveRolesAsync(institutionId, cancellationToken))
            .Select(role => new { role.Id, role.Name, role.Description, role.IsSystem });

        return Ok(roles);
    }

    [HttpPost]
    [Authorize(Policy = "Permission:roles.manage")]
    public async Task<IActionResult> CreateRole(
        Guid institutionId, [FromBody] CreateInstitutionRoleRequest request, CancellationToken cancellationToken)
    {
        if (!HasInstitutionScope(institutionId)) return Forbid();
        if (request is null || string.IsNullOrWhiteSpace(request.Name)) return BadRequest();

        var normalizedName = request.Name.Trim().ToUpperInvariant();
        if (await _repository.RoleNameExistsAsync(institutionId, normalizedName, cancellationToken))
            return Conflict();

        var role = new InstitutionRole(institutionId, request.Name, request.Description);
        await _repository.AddRoleAsync(role, cancellationToken);
        return CreatedAtAction(nameof(GetRoles), new { institutionId }, new { role.Id, role.Name });
    }

    [HttpPut("{roleId:guid}")]
    [Authorize(Policy = "Permission:roles.manage")]
    public async Task<IActionResult> RenameRole(
        Guid institutionId, Guid roleId, [FromBody] UpdateInstitutionRoleRequest request, CancellationToken cancellationToken)
    {
        if (!HasInstitutionScope(institutionId)) return Forbid();
        var role = await _repository.GetRoleAsync(institutionId, roleId, cancellationToken);
        if (role is null) return NotFound();

        var previousName = role.Name;
        try { role.Rename(request.Name, request.Description); }
        catch (InvalidOperationException) { return Conflict(); }
        catch (ArgumentException) { return BadRequest(); }

        var legacyMemberships = await _repository.GetLegacyMembershipsAsync(
            institutionId, previousName, cancellationToken);
        foreach (var membership in legacyMemberships)
            membership.ChangeLegacyRole(role.Name);

        await _repository.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpDelete("{roleId:guid}")]
    [Authorize(Policy = "Permission:roles.manage")]
    public async Task<IActionResult> DeactivateRole(
        Guid institutionId, Guid roleId, CancellationToken cancellationToken)
    {
        if (!HasInstitutionScope(institutionId)) return Forbid();
        var role = await _repository.GetRoleAsync(institutionId, roleId, cancellationToken);
        if (role is null) return NotFound();

        if (role.IsSystem) return Conflict(new { error = "System roles cannot be deactivated." });
        if (await _repository.HasAssignmentsAsync(roleId, cancellationToken))
            return Conflict(new { error = "A role assigned to users cannot be deactivated." });

        role.Deactivate();
        await _repository.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpGet("{roleId:guid}/permissions")]
    [Authorize(Policy = "Permission:roles.read")]
    public async Task<IActionResult> GetRolePermissions(
        Guid institutionId, Guid roleId, CancellationToken cancellationToken)
    {
        if (!HasInstitutionScope(institutionId)) return Forbid();
        var exists = await _repository.RoleExistsAsync(institutionId, roleId, cancellationToken);
        if (!exists) return NotFound();

        var permissions = await _repository.GetRolePermissionCodesAsync(
            institutionId, roleId, cancellationToken);
        return Ok(permissions);
    }

    [HttpPut("{roleId:guid}/permissions")]
    [Authorize(Policy = "Permission:roles.manage")]
    public async Task<IActionResult> ReplaceRolePermissions(
        Guid institutionId, Guid roleId, [FromBody] ReplaceRolePermissionsRequest request, CancellationToken cancellationToken)
    {
        if (!HasInstitutionScope(institutionId)) return Forbid();
        if (request?.PermissionCodes is null) return BadRequest();

        var role = await _repository.GetRoleAsync(institutionId, roleId, cancellationToken);
        if (role is null) return NotFound();

        var requested = request.PermissionCodes
            .Where(code => !string.IsNullOrWhiteSpace(code))
            .Select(code => code.Trim())
            .Distinct(StringComparer.Ordinal)
            .ToHashSet(StringComparer.Ordinal);

        var valid = await _repository.GetValidPermissionCodesAsync(requested, cancellationToken);
        if (valid.Count != requested.Count) return BadRequest(new { error = "One or more permission codes are invalid." });

        if (role.NormalizedName == "OWNER"
            && ProtectedOwnerPermissions.Any(code => !requested.Contains(code)))
            return Conflict(new { error = "Critical Owner permissions cannot be removed." });

        if (role.NormalizedName == "ADMIN"
            && (!requested.Contains("institution.settings.manage") || !requested.Contains("privacy.manage")))
            return Conflict(new { error = "Institution administrators must retain access to institutional settings and privacy management." });

        if (role.IsSystem
            && (role.NormalizedName is "STUDENT" or "GUARDIAN" or "PARENT")
            && requested.Overlaps(LearnerRestrictedPermissions))
            return BadRequest(new { error = "Learner roles cannot receive institution-wide academic or administrative permissions." });

        if (role.IsSystem && role.NormalizedName == "TEACHER"
            && requested.Overlaps(TeacherRestrictedPermissions))
            return BadRequest(new { error = "Teacher data access requires section-scoped authorization, which is not enabled yet." });

        await _repository.ReplaceRolePermissionsAsync(
            institutionId, roleId, requested, cancellationToken);
        return NoContent();
    }

    private bool HasInstitutionScope(Guid institutionId)
        => _tenantContext.InstitutionId == institutionId;

    public sealed record CreateInstitutionRoleRequest(string Name, string? Description);
    public sealed record UpdateInstitutionRoleRequest(string Name, string? Description);
    public sealed record ReplaceRolePermissionsRequest(IReadOnlyCollection<string> PermissionCodes);
}
