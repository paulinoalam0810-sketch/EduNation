using System.Security.Claims;
using EduNation.Application.Institutions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EduNation.API.Controllers;

[ApiController]
[Route("api/superadmin/institutions")]
[Authorize(Roles = "SuperAdmin")]
public sealed class SuperAdminInstitutionsController : ControllerBase
{
    private readonly UpdateGlobalInstitutionUseCase _updateInstitution;
    private readonly DeactivateInstitutionUseCase _deactivateInstitution;

    public SuperAdminInstitutionsController(
        UpdateGlobalInstitutionUseCase updateInstitution,
        DeactivateInstitutionUseCase deactivateInstitution)
    {
        _updateInstitution = updateInstitution;
        _deactivateInstitution = deactivateInstitution;
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateGlobalInstitutionRequest request,
        CancellationToken cancellationToken)
    {
        if (User.FindFirstValue("institution_id") is not null) return Forbid();
        var actorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(actorId)) return Unauthorized();
        if (request is null || string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length > 150
            || string.IsNullOrWhiteSpace(request.Reason)
            || request.Reason.Trim().Length < 10 || request.Reason.Trim().Length > 500)
            return BadRequest(new { error = "A name and an audit reason of 10 to 500 characters are required." });

        var institution = await _updateInstitution.ExecuteAsync(
            id, request.Name, actorId, request.Reason, cancellationToken);
        return institution is null ? NotFound() : Ok(institution);
    }

    [HttpPost("{id:guid}/deactivate")]
    public async Task<IActionResult> Deactivate(Guid id, [FromBody] SuperAdminReasonRequest request,
        CancellationToken cancellationToken)
    {
        if (User.FindFirstValue("institution_id") is not null) return Forbid();
        var actorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(actorId)) return Unauthorized();
        if (request is null || string.IsNullOrWhiteSpace(request.Reason)
            || request.Reason.Trim().Length < 10 || request.Reason.Trim().Length > 500)
            return BadRequest(new { error = "An audit reason of 10 to 500 characters is required." });

        var deactivated = await _deactivateInstitution.ExecuteAsync(id, actorId, request.Reason, cancellationToken);
        return deactivated ? NoContent() : NotFound();
    }

    public sealed record UpdateGlobalInstitutionRequest(string Name, string Reason);
    public sealed record SuperAdminReasonRequest(string Reason);
}
