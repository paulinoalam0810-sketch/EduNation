using EduNation.Application.InstitutionReports;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EduNation.API.Controllers;

[ApiController]
[Route("api/reports/academic-periods")]
[Authorize]
public sealed class InstitutionAcademicReportsController : ControllerBase
{
    private readonly GetAcademicPeriodAcademicOverviewUseCase _academicOverview;
    private readonly GetAcademicPeriodAttendanceOverviewUseCase _attendanceOverview;

    public InstitutionAcademicReportsController(
        GetAcademicPeriodAcademicOverviewUseCase academicOverview,
        GetAcademicPeriodAttendanceOverviewUseCase attendanceOverview)
    {
        _academicOverview = academicOverview;
        _attendanceOverview = attendanceOverview;
    }

    [HttpGet("{academicPeriodId:guid}/academic")]
    [Authorize(Policy = "Permission:grades.read")]
    public async Task<IActionResult> GetAcademicOverview(Guid academicPeriodId, CancellationToken cancellationToken)
    {
        var report = await _academicOverview.ExecuteAsync(academicPeriodId, cancellationToken);
        return report is null ? NotFound() : Ok(report);
    }

    [HttpGet("{academicPeriodId:guid}/attendance")]
    [Authorize(Policy = "Permission:attendance.read")]
    public async Task<IActionResult> GetAttendanceOverview(Guid academicPeriodId, CancellationToken cancellationToken)
    {
        var report = await _attendanceOverview.ExecuteAsync(academicPeriodId, cancellationToken);
        return report is null ? NotFound() : Ok(report);
    }
}
