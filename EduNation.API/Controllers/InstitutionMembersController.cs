using EduNation.Application.Abstractions.Tenancy;
using EduNation.Application.Abstractions.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EduNation.API.Controllers;

[ApiController]
[Route("api/institutions/{institutionId:guid}/members")]
[Authorize]
public sealed class InstitutionMembersController : ControllerBase
{
    private readonly ITenantContext _tenantContext;
    private readonly IInstitutionMemberManagementService _members;

    public InstitutionMembersController(
        ITenantContext tenantContext,
        IInstitutionMemberManagementService members)
    {
        _tenantContext = tenantContext;
        _members = members;
    }

    [HttpGet("{userId}/roles")]
    [Authorize(Policy = "Permission:institution.members.read")]
    public async Task<IActionResult> GetMemberRoles(
        Guid institutionId, string userId, CancellationToken cancellationToken)
    {
        if (_tenantContext.InstitutionId != institutionId) return Forbid();
        var result = await _members.GetRolesAsync(institutionId, userId, cancellationToken);
        return result is null ? NotFound() : Ok(new { result.Status, roles = result.Roles });
    }

    [HttpPut("{userId}/roles")]
    [Authorize(Policy = "Permission:institution.members.manage")]
    public async Task<IActionResult> ReplaceMemberRoles(
        Guid institutionId, string userId,
        [FromBody] ReplaceMemberRolesRequest request, CancellationToken cancellationToken)
    {
        if (_tenantContext.InstitutionId != institutionId) return Forbid();
        if (request?.RoleIds is null || request.RoleIds.Count == 0) return BadRequest();

        var actingUserId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
            ?? User.FindFirst("sub")?.Value;
        if (string.IsNullOrWhiteSpace(actingUserId)) return Forbid();

        var status = await _members.ReplaceRolesAsync(
            institutionId, actingUserId, userId, request.RoleIds, User.IsInRole("SuperAdmin"), cancellationToken);
        return MapStatus(status);
    }

    [HttpPost("ownership/transfer")]
    [Authorize(Policy = "Permission:institution.members.manage")]
    public async Task<IActionResult> TransferOwnership(
        Guid institutionId, [FromBody] TransferOwnershipRequest request, CancellationToken cancellationToken)
    {
        if (_tenantContext.InstitutionId != institutionId) return Forbid();
        var actingUserId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
            ?? User.FindFirst("sub")?.Value;
        if (string.IsNullOrWhiteSpace(actingUserId)) return Forbid();

        return MapStatus(await _members.TransferOwnershipAsync(
            institutionId, actingUserId, request?.TargetUserId ?? string.Empty, cancellationToken));
    }

    [HttpPost("{userId}/suspend")]
    [Authorize(Policy = "Permission:institution.members.manage")]
    public async Task<IActionResult> SuspendMember(
        Guid institutionId, string userId, CancellationToken cancellationToken)
    {
        if (_tenantContext.InstitutionId != institutionId) return Forbid();
        return MapStatus(await _members.SuspendAsync(institutionId, userId, cancellationToken));
    }

    [HttpPost("{userId}/reactivate")]
    [Authorize(Policy = "Permission:institution.members.manage")]
    public async Task<IActionResult> ReactivateMember(
        Guid institutionId, string userId, CancellationToken cancellationToken)
    {
        if (_tenantContext.InstitutionId != institutionId) return Forbid();
        return MapStatus(await _members.ReactivateAsync(institutionId, userId, cancellationToken));
    }

    [HttpPost("{userId}/revoke")]
    [Authorize(Policy = "Permission:institution.members.manage")]
    public async Task<IActionResult> RevokeMember(
        Guid institutionId, string userId, CancellationToken cancellationToken)
    {
        if (_tenantContext.InstitutionId != institutionId) return Forbid();
        return MapStatus(await _members.RevokeAsync(institutionId, userId, cancellationToken));
    }

    private IActionResult MapStatus(MemberManagementStatus status) => status switch
    {
        MemberManagementStatus.Success => NoContent(),
        MemberManagementStatus.NotFound => NotFound(),
        MemberManagementStatus.Inactive => Conflict(new { error = "Only active members can receive roles or be suspended." }),
        MemberManagementStatus.InvalidRoles => BadRequest(new { error = "One or more roles are invalid for this institution." }),
        MemberManagementStatus.OwnerAssignmentRequiresSuperAdmin => Forbid(),
        MemberManagementStatus.AdminAssignmentRequiresOwner => Forbid(),
        MemberManagementStatus.RestrictedAccountType => Forbid(),
        MemberManagementStatus.LastOwner => Conflict(new { error = "The institution must always have at least one active Owner." }),
        MemberManagementStatus.NotOwner => Forbid(),
        MemberManagementStatus.InvalidOwnershipTransfer => BadRequest(new { error = "Choose another active member of this institution to receive ownership." }),
        _ => StatusCode(StatusCodes.Status500InternalServerError)
    };

    public sealed record ReplaceMemberRolesRequest(IReadOnlyCollection<Guid> RoleIds);
    public sealed record TransferOwnershipRequest(string TargetUserId);
}
