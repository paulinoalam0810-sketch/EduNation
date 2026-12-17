using System.Security.Claims;
using EduNation.API.Security;
using EduNation.Application.Abstractions.Persistence;
using EduNation.Domain.Entities;
using EduNation.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace EduNation.API.Controllers;

[ApiController]
[Route("api/superadmin/mfa")]
[Authorize(Roles = "SuperAdmin")]
public sealed class SuperAdminMfaController : ControllerBase
{
    private readonly UserManager<IdentityUser> _userManager;
    private readonly IAuthPersistenceRepository _authRepository;
    private readonly RefreshTokenService _refreshTokens;
    private readonly ApplicationDbContext _dbContext;

    public SuperAdminMfaController(
        UserManager<IdentityUser> userManager,
        IAuthPersistenceRepository authRepository,
        RefreshTokenService refreshTokens,
        ApplicationDbContext dbContext)
    {
        _userManager = userManager;
        _authRepository = authRepository;
        _refreshTokens = refreshTokens;
        _dbContext = dbContext;
    }

    [HttpPost("teacher-reset")]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> ResetTeacherMfa(
        [FromBody] ResetTeacherMfaRequest request,
        CancellationToken cancellationToken)
    {
        if (User.FindFirstValue("institution_id") is not null)
            return Forbid();

        var actorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(actorId))
            return Unauthorized();

        if (request is null
            || !Guid.TryParse(request.InstitutionId, out var institutionId)
            || institutionId == Guid.Empty
            || string.IsNullOrWhiteSpace(request.Email)
            || string.IsNullOrWhiteSpace(request.Reason)
            || request.Reason.Trim().Length < 10
            || request.Reason.Trim().Length > 500)
            return BadRequest(new { error = "A valid institution, teacher email and audit reason of 10 to 500 characters are required." });

        if (!await _authRepository.IsInstitutionActiveAsync(institutionId, cancellationToken))
            return NotFound();

        var teacher = await _userManager.FindByEmailAsync(request.Email.Trim());
        if (teacher is null)
            return NotFound();

        var isSuperAdmin = await _userManager.IsInRoleAsync(teacher, "SuperAdmin");
        var isTeacher = await _authRepository.IsTeacherAccountAsync(teacher.Id, institutionId, cancellationToken);
        if (isSuperAdmin || !isTeacher)
            return NotFound();

        if (!teacher.TwoFactorEnabled)
            return Conflict(new { error = "MFA is already disabled. The teacher can enroll using the normal setup flow." });

        var disableResult = await _userManager.SetTwoFactorEnabledAsync(teacher, false);
        if (!disableResult.Succeeded)
            return BadRequest(disableResult.Errors.Select(error => new { error.Code, error.Description }));

        var keyResetResult = await _userManager.ResetAuthenticatorKeyAsync(teacher);
        if (!keyResetResult.Succeeded)
            return BadRequest(keyResetResult.Errors.Select(error => new { error.Code, error.Description }));

        await _userManager.UpdateSecurityStampAsync(teacher);
        await _userManager.ResetAccessFailedCountAsync(teacher);
        await _refreshTokens.RevokeAllAsync(teacher.Id, cancellationToken);
        await _authRepository.RevokeSuperAdminGrantsAsync(
            teacher.Id, "Teacher MFA was reset by platform administration.", cancellationToken);

        _dbContext.SuperAdminAuditLogs.Add(new SuperAdminAuditLog(
            actorId,
            institutionId,
            "TeacherMfaReset",
            request.Reason,
            teacher.Id,
            "{\"mfaDisabled\":true,\"authenticatorKeyReset\":true,\"sessionsRevoked\":true}"));
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(new
        {
            message = "Teacher MFA was reset. The teacher must sign in with their password and enroll a new authenticator.",
            institutionId,
            requiresMfaSetup = true
        });
    }

    public sealed record ResetTeacherMfaRequest(string InstitutionId, string Email, string Reason);
}
