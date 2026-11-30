using EduNation.Application.CourseSchedules;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EduNation.API.Controllers;

[ApiController]
[Route("api/course-schedules")]
[Authorize(Policy = "Permission:courses.read")]
public sealed class CourseSchedulesController : ControllerBase
{
    private readonly CourseScheduleService _service;

    public CourseSchedulesController(CourseScheduleService service) => _service = service;

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
        => Ok(await _service.GetAllAsync(cancellationToken));

    [HttpPost]
    [Authorize(Policy = "Permission:courses.manage")]
    public async Task<IActionResult> Create(
        CourseScheduleRequest request, CancellationToken cancellationToken)
    {
        var result = await _service.CreateAsync(request, cancellationToken);
        return Created("/api/course-schedules", result);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = "Permission:courses.manage")]
    public async Task<IActionResult> Update(
        Guid id, CourseScheduleRequest request, CancellationToken cancellationToken)
        => Ok(await _service.UpdateAsync(id, request, cancellationToken));

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = "Permission:courses.manage")]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken cancellationToken)
    {
        await _service.DeactivateAsync(id, cancellationToken);
        return NoContent();
    }
}
