using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using EduNation.Application.Attendances;
namespace EduNation.API.Controllers;
[ApiController]
[Route("api/attendance-sessions")]
[Authorize(Policy="Permission:attendance.read")]
public sealed class AttendanceSessionsController : ControllerBase
{
    private readonly CreateAttendanceSessionUseCase _create;
    private readonly GetAttendanceSessionsBySectionAndDateUseCase _getByDate;
    public AttendanceSessionsController(CreateAttendanceSessionUseCase create,GetAttendanceSessionsBySectionAndDateUseCase getByDate){_create=create;_getByDate=getByDate;}
    [Authorize(Policy="Permission:attendance.manage")]
    [HttpPost]
    public async Task<IActionResult> Create(AttendanceSessionRequest request,CancellationToken cancellationToken)
    { var result=await _create.ExecuteAsync(request,cancellationToken); return CreatedAtAction(nameof(GetBySectionAndDate),new{sectionId=result.CourseSectionId,date=result.SessionDate},result); }
    [HttpGet("section/{sectionId:guid}/date/{date}")]
    public async Task<IActionResult> GetBySectionAndDate(Guid sectionId,DateOnly date,CancellationToken cancellationToken)
        => Ok(await _getByDate.ExecuteAsync(sectionId,date,cancellationToken));
}
