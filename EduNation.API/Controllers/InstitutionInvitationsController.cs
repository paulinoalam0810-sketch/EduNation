using System.Security.Claims;
using EduNation.Application.Abstractions.Persistence;
using EduNation.Application.Abstractions.Tenancy;
using EduNation.Application.Institutions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace EduNation.API.Controllers;

[ApiController]
[Route("api/institutions/{institutionId:guid}/invitations")]
[Authorize]
public sealed class InstitutionInvitationsController : ControllerBase
{
    private readonly IInstitutionInvitationManagementService _invitations;
    private readonly ITenantContext _tenantContext;
    private readonly IConfiguration _configuration;
    private readonly IWebHostEnvironment _environment;

    public InstitutionInvitationsController(
        IInstitutionInvitationManagementService invitations,
        ITenantContext tenantContext,
        IConfiguration configuration, IWebHostEnvironment environment)
    {
        _invitations = invitations;
        _tenantContext = tenantContext;
        _configuration = configuration;
        _environment = environment;
    }

    [HttpGet]
    [Authorize(Policy = "Permission:institution.members.read")]
    public async Task<IActionResult> GetInvitations(Guid institutionId, CancellationToken cancellationToken)
    {
        if (_tenantContext.InstitutionId != institutionId) return Forbid();
        return Ok(await _invitations.GetPendingAsync(institutionId, cancellationToken));
    }

    [HttpPost]
    [EnableRateLimiting("invitation")]
    [Authorize(Policy = "Permission:institution.members.manage")]
    public Task<IActionResult> CreateInvitation(
        Guid institutionId, [FromBody] CreateInvitationRequest request, CancellationToken cancellationToken)
        => CreateInvitationCore(institutionId, request, cancellationToken);

    [HttpPost("owner")]
    [EnableRateLimiting("invitation")]
    [Authorize(Roles = "SuperAdmin")]
    public Task<IActionResult> CreateInitialOwnerInvitation(
        Guid institutionId, [FromBody] CreateInvitationRequest request, CancellationToken cancellationToken)
        => CreateInvitationCore(institutionId, request, cancellationToken, ownerOnly: true);

    private async Task<IActionResult> CreateInvitationCore(
        Guid institutionId, CreateInvitationRequest request,
        CancellationToken cancellationToken, bool ownerOnly = false)
    {
        if (!_environment.IsDevelopment() && !_environment.IsEnvironment("Testing"))
            return StatusCode(StatusCodes.Status410Gone, new { error = "Account invitations are disabled in this deployment." });
        if (_tenantContext.InstitutionId != institutionId) return Forbid();
        var inviterId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(inviterId)) return Unauthorized();

        var result = await _invitations.CreateAsync(
            institutionId, inviterId, request?.Email, request?.RoleId ?? Guid.Empty,
            request?.Reason, ownerOnly, User.IsInRole("SuperAdmin"),
            _configuration["App:PublicBaseUrl"], cancellationToken);
        return result.Status switch
        {
            InvitationOperationStatus.Success => Created(
                $"/api/invitations/accept?institutionId={institutionId}",
                new
                {
                    id = result.InvitationId,
                    result.Email,
                    result.ExpiresAt,
                    emailDelivered = result.EmailDelivered,
                    emailQueued = result.EmailQueued
                }),
            InvitationOperationStatus.Forbidden => Forbid(),
            InvitationOperationStatus.Conflict => Conflict(new { error = "An active invitation already exists for this email." }),
            InvitationOperationStatus.Invalid => BadRequest(new { error = "The invitation details or requested role are invalid." }),
            _ => StatusCode(StatusCodes.Status500InternalServerError)
        };
    }

    [HttpDelete("{invitationId:guid}")]
    [Authorize(Policy = "Permission:institution.members.manage")]
    public async Task<IActionResult> RevokeInvitation(
        Guid institutionId, Guid invitationId, CancellationToken cancellationToken)
    {
        if (_tenantContext.InstitutionId != institutionId) return Forbid();
        return MapRevokeStatus(await _invitations.RevokeAsync(institutionId, invitationId, cancellationToken));
    }

    [HttpPost("~/api/invitations/accept")]
    [EnableRateLimiting("invitation")]
    [AllowAnonymous]
    public async Task<IActionResult> AcceptInvitation(
        [FromQuery] Guid institutionId, [FromBody] AcceptInvitationRequest request,
        CancellationToken cancellationToken)
    {
        if (!_environment.IsDevelopment() && !_environment.IsEnvironment("Testing"))
            return StatusCode(StatusCodes.Status410Gone, new { error = "Invitation acceptance is disabled in this deployment." });
        var result = await _invitations.AcceptAsync(
            institutionId, request?.Token, request?.Password, cancellationToken);
        return result.Status switch
        {
            InvitationOperationStatus.Success => Ok(new
            {
                id = result.UserId,
                result.Email,
                institutionId,
                role = result.RoleName
            }),
            InvitationOperationStatus.PasswordRequired => BadRequest(new { error = "A password is required for a new account." }),
            InvitationOperationStatus.EmailConfirmationRequired => BadRequest(new { error = "The existing account email must be confirmed before accepting an invitation." }),
            InvitationOperationStatus.InstitutionInactive => BadRequest(new { error = "Institution is not active." }),
            InvitationOperationStatus.RoleInactive => BadRequest(new { error = "The invited role is no longer active." }),
            InvitationOperationStatus.Conflict => Conflict(new { error = "The user already belongs to this institution." }),
            InvitationOperationStatus.IdentityFailure => BadRequest(
                result.Errors?.Select(error => new { error.Code, error.Description })),
            _ => BadRequest(new { error = "Invitation is invalid or expired." })
        };
    }

    private IActionResult MapRevokeStatus(InvitationOperationStatus status) => status switch
    {
        InvitationOperationStatus.Success => NoContent(),
        InvitationOperationStatus.NotFound => NotFound(),
        InvitationOperationStatus.Conflict => Conflict(new { error = "An accepted invitation cannot be revoked." }),
        _ => BadRequest()
    };

    public sealed record CreateInvitationRequest(string Email, Guid RoleId, string? Reason = null);
    public sealed record AcceptInvitationRequest(string Token, string? Password);
}
