using System.Security.Claims;
using EduNation.Application.SuperAdminAudit;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EduNation.API.Controllers;

[ApiController]
[Route("api/superadmin")]
[Authorize(Roles = "SuperAdmin")]
public sealed class SuperAdminAuditController : ControllerBase
{
    private readonly GetSuperAdminAuditLogsUseCase _getAuditLogs;
    private readonly RevokeSuperAdminAccessGrantUseCase _revokeAccessGrant;

    public SuperAdminAuditController(
        GetSuperAdminAuditLogsUseCase getAuditLogs,
        RevokeSuperAdminAccessGrantUseCase revokeAccessGrant)
    {
        _getAuditLogs = getAuditLogs;
        _revokeAccessGrant = revokeAccessGrant;
    }

    [HttpGet("audit")]
    public async Task<IActionResult> GetAuditLogs(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        if (User.FindFirstValue("institution_id") is not null)
            return Forbid();

        return Ok(await _getAuditLogs.ExecuteAsync(page, pageSize, cancellationToken));
    }

    [HttpGet("access-grants")]
    public async Task<IActionResult> GetAccessGrants(CancellationToken cancellationToken)
    {
        if (User.FindFirstValue("institution_id") is not null) return Forbid();
        return Ok(await _getAuditLogs.GetAccessGrantsAsync(cancellationToken));
    }
    [HttpPost("access-grants/{grantId:guid}/revoke")]
    public async Task<IActionResult> RevokeAccessGrant(
        Guid grantId,
        [FromBody] RevokeGrantRequest request,
        CancellationToken cancellationToken)
    {
        if (User.FindFirstValue("institution_id") is not null)
            return Forbid();

        if (request is null || string.IsNullOrWhiteSpace(request.Reason)
            || request.Reason.Trim().Length < 10 || request.Reason.Trim().Length > 500)
            return BadRequest(new { error = "A reason of 10 to 500 characters is required." });

        var actorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(actorId))
            return Unauthorized();

        var revoked = await _revokeAccessGrant.ExecuteAsync(
            grantId, actorId, request?.Reason ?? string.Empty, cancellationToken);
        return revoked ? NoContent() : NotFound();
    }

    public sealed record RevokeGrantRequest(string Reason);
}
