using System.Security.Claims;
using EduNation.Application.Abstractions.Persistence;
using EduNation.Application.Finance;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EduNation.API.Controllers;

[ApiController]
[Route("api/my-finance")]
[Authorize]
public sealed class MyFinanceController : ControllerBase
{
    private readonly IMyAcademicRepository _academicRepository;
    private readonly InstitutionFinanceService _finance;

    public MyFinanceController(IMyAcademicRepository academicRepository, InstitutionFinanceService finance)
    {
        _academicRepository = academicRepository;
        _finance = finance;
    }

    [HttpGet("student/statement")]
    public async Task<IActionResult> GetMyStatement(CancellationToken cancellationToken)
    {
        if (!User.IsInRole("Student")) return Forbid();
        var email = CurrentEmail();
        if (email is null) return NotFound();

        var student = await _academicRepository.FindActiveStudentByEmailAsync(email, cancellationToken);
        if (student is null) return NotFound();

        return Ok(await _finance.GetStudentStatementAsync(student.Id, cancellationToken));
    }

    [HttpGet("guardian/students/{studentId:guid}/statement")]
    public async Task<IActionResult> GetLinkedStudentStatement(Guid studentId, CancellationToken cancellationToken)
    {
        if (!(User.IsInRole("Tutor") || User.IsInRole("Guardian"))) return Forbid();
        var email = CurrentEmail();
        if (email is null) return NotFound();

        var guardian = await _academicRepository.FindActiveGuardianByEmailAsync(email, cancellationToken);
        if (guardian is null
            || !await _academicRepository.HasApprovedGuardianLinkAsync(guardian.Id, studentId, cancellationToken))
            return NotFound();

        return Ok(await _finance.GetStudentStatementAsync(studentId, cancellationToken));
    }

    private string? CurrentEmail()
    {
        var email = User.FindFirstValue(ClaimTypes.Email)?.Trim().ToLowerInvariant();
        return string.IsNullOrWhiteSpace(email) ? null : email;
    }
}
