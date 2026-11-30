using System.Security.Claims;
using EduNation.Application.Abstractions.Tenancy;
using EduNation.Application.Institutions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EduNation.API.Controllers;

[Route("api/institutions")]
[ApiController]
[Authorize]
public sealed class InstitutionsController : ControllerBase
{
    private readonly ITenantContext _tenantContext;
    private readonly GetInstitutionsUseCase _getInstitutions;
    private readonly GetInstitutionByIdUseCase _getInstitutionById;
    private readonly GetInstitutionUsersUseCase _getInstitutionUsers;
    private readonly CreateInstitutionUseCase _createInstitution;
    private readonly UpdateInstitutionProfileUseCase _updateInstitutionProfile;

    public InstitutionsController(
        ITenantContext tenantContext,
        GetInstitutionsUseCase getInstitutions,
        GetInstitutionByIdUseCase getInstitutionById,
        GetInstitutionUsersUseCase getInstitutionUsers,
        CreateInstitutionUseCase createInstitution,
        UpdateInstitutionProfileUseCase updateInstitutionProfile)
    {
        _tenantContext = tenantContext;
        _getInstitutions = getInstitutions;
        _getInstitutionById = getInstitutionById;
        _getInstitutionUsers = getInstitutionUsers;
        _createInstitution = createInstitution;
        _updateInstitutionProfile = updateInstitutionProfile;
    }

    [HttpGet]
    public async Task<IActionResult> GetInstitutions(CancellationToken cancellationToken)
    {
        if (_tenantContext.InstitutionId is null && !_tenantContext.IsSuperAdmin)
            return Forbid();

        var institutions = await _getInstitutions.ExecuteAsync(
            _tenantContext.InstitutionId, cancellationToken);
        return Ok(institutions);
    }

    [HttpPost]
    [Authorize(Roles = "SuperAdmin")]
    public async Task<IActionResult> CreateInstitution(
        [FromBody] CreateInstitutionRequest request,
        CancellationToken cancellationToken)
    {
        if (request is null
            || string.IsNullOrWhiteSpace(request.Name)
            || string.IsNullOrWhiteSpace(request.Code)
            || string.IsNullOrWhiteSpace(request.Reason)
            || request.Reason.Trim().Length < 10
            || request.Reason.Trim().Length > 500)
        {
            return BadRequest(new { error = "A reason of 10 to 500 characters is required for this SuperAdmin action." });
        }

        var actorUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(actorUserId))
            return Unauthorized();

        var institution = await _createInstitution.ExecuteAsync(
            request.Name, request.Code, actorUserId, request.Reason, cancellationToken);

        return CreatedAtAction(nameof(GetInstitutionById), new { id = institution.Id }, institution);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetInstitutionById(Guid id, CancellationToken cancellationToken)
    {
        if (!CanAccessInstitution(id))
            return NotFound();

        var institution = await _getInstitutionById.ExecuteAsync(id, cancellationToken);
        return institution is null ? NotFound() : Ok(institution);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = "Permission:institution.settings.manage")]
    public async Task<IActionResult> UpdateInstitutionProfile(
        Guid id,
        [FromBody] UpdateInstitutionProfileRequest request,
        CancellationToken cancellationToken)
    {
        if (!CanAccessInstitution(id))
            return Forbid();

        if (request is null || string.IsNullOrWhiteSpace(request.Name))
            return BadRequest(new { error = "Institution name is required." });

        var institution = await _updateInstitutionProfile.ExecuteAsync(
            id, request.Name, request.ContactEmail, request.Phone, request.Website,
            request.Address, request.City, request.Province, request.Country, cancellationToken);

        return institution is null ? NotFound() : Ok(institution);
    }

    [HttpPost("{id:guid}/users")]
    [Authorize(Roles = "SuperAdmin,Owner")]
    public IActionResult AssociateUser(Guid id, [FromBody] AssociateUserRequest request)
        => StatusCode(StatusCodes.Status410Gone, new
        {
            error = "Direct member association is disabled. Use the institution invitation workflow."
        });

    [HttpGet("{id:guid}/users")]
    [Authorize(Policy = "Permission:institution.members.read")]
    public async Task<IActionResult> GetInstitutionUsers(Guid id, CancellationToken cancellationToken)
    {
        if (!CanAccessInstitution(id))
            return Forbid();

        var users = await _getInstitutionUsers.ExecuteAsync(id, cancellationToken);
        return users is null ? NotFound() : Ok(users);
    }

    private bool CanAccessInstitution(Guid institutionId)
        => _tenantContext.InstitutionId == institutionId;
}

public sealed class CreateInstitutionRequest
{
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
}

public sealed class UpdateInstitutionProfileRequest
{
    public string Name { get; set; } = string.Empty;
    public string? ContactEmail { get; set; }
    public string? Phone { get; set; }
    public string? Website { get; set; }
    public string? Address { get; set; }
    public string? City { get; set; }
    public string? Province { get; set; }
    public string? Country { get; set; }
}

public sealed class AssociateUserRequest
{
    public string UserId { get; set; } = string.Empty;
    public string? Role { get; set; }
}
