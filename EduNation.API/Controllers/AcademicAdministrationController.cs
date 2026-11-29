using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using EduNation.Application.AcademicAdministration;
namespace EduNation.API.Controllers;
[ApiController]
[Route("api/academic-administration")]
[Authorize]
public sealed class AcademicAdministrationController : ControllerBase
{
 private readonly AcademicAdministrationService _service; public AcademicAdministrationController(AcademicAdministrationService service)=>_service=service;
 [HttpGet("campuses")][Authorize(Policy="Permission:courses.read")] public async Task<IActionResult> Campuses(CancellationToken ct)=>Ok(await _service.Campuses(ct));
 [HttpPost("campuses")][Authorize(Policy="Permission:courses.manage")] public async Task<IActionResult> CreateCampus(CampusRequest r,CancellationToken ct){var x=await _service.CreateCampus(r,ct);return CreatedAtAction(nameof(GetCampus),new{id=x.Id},x);}
 [HttpGet("campuses/{id:guid}")][Authorize(Policy="Permission:courses.read")] public async Task<IActionResult> GetCampus(Guid id,CancellationToken ct)=>Ok(await _service.GetCampus(id,ct));
 [HttpPut("campuses/{id:guid}")][Authorize(Policy="Permission:courses.manage")] public async Task<IActionResult> UpdateCampus(Guid id,CampusRequest r,CancellationToken ct)=>Ok(await _service.UpdateCampus(id,r,ct));
 [HttpDelete("campuses/{id:guid}")][Authorize(Policy="Permission:courses.manage")] public async Task<IActionResult> DeactivateCampus(Guid id,CancellationToken ct){await _service.DeactivateCampus(id,ct);return NoContent();}
 [HttpGet("education-levels/standard")][Authorize(Policy="Permission:courses.read")] public async Task<IActionResult> StandardLevels(CancellationToken ct)=>Ok(await _service.StandardLevels(ct));
 [HttpGet("education-levels")][Authorize(Policy="Permission:courses.read")] public async Task<IActionResult> InstitutionLevels(CancellationToken ct)=>Ok(await _service.InstitutionLevels(ct));
 [HttpPost("education-levels")][Authorize(Policy="Permission:courses.manage")] public async Task<IActionResult> CreateLevel(InstitutionLevelRequest r,CancellationToken ct)=>Ok(await _service.CreateLevel(r,ct));
 [HttpPatch("education-levels/{id:guid}/name")][Authorize(Policy="Permission:courses.manage")] public async Task<IActionResult> RenameLevel(Guid id,RenameLevelRequest r,CancellationToken ct)=>Ok(await _service.RenameLevel(id,r,ct));
 [HttpPatch("education-levels/{id:guid}/enabled")][Authorize(Policy="Permission:courses.manage")] public async Task<IActionResult> EnableLevel(Guid id,EnableLevelRequest r,CancellationToken ct)=>Ok(await _service.EnableLevel(id,r,ct));
 [HttpGet("education-levels/{id:guid}/grades")][Authorize(Policy="Permission:courses.read")] public async Task<IActionResult> Grades(Guid id,CancellationToken ct)=>Ok(await _service.Grades(id,ct));
 [HttpPost("education-levels/{id:guid}/grades")][Authorize(Policy="Permission:courses.manage")] public async Task<IActionResult> CreateGrade(Guid id,EducationGradeRequest r,CancellationToken ct)=>Ok(await _service.CreateGrade(id,r,ct));
 [HttpPut("grades/{id:guid}")][Authorize(Policy="Permission:courses.manage")] public async Task<IActionResult> UpdateGrade(Guid id,EducationGradeRequest r,CancellationToken ct)=>Ok(await _service.UpdateGrade(id,r,ct));
 [HttpDelete("grades/{id:guid}")][Authorize(Policy="Permission:courses.manage")] public async Task<IActionResult> DeactivateGrade(Guid id,CancellationToken ct){await _service.DeactivateGrade(id,ct);return NoContent();}
 [HttpGet("subjects/catalog")][Authorize(Policy="Permission:courses.read")] public async Task<IActionResult> SubjectCatalog(CancellationToken ct)=>Ok(await _service.SubjectCatalog(ct));
 [HttpGet("subjects")][Authorize(Policy="Permission:courses.read")] public async Task<IActionResult> InstitutionSubjects(CancellationToken ct)=>Ok(await _service.InstitutionSubjects(ct));
 [HttpPost("subjects")][Authorize(Policy="Permission:courses.manage")] public async Task<IActionResult> EnableSubject(InstitutionSubjectRequest r,CancellationToken ct)=>Ok(await _service.EnableSubject(r,ct));
 [HttpPatch("subjects/{id:guid}/name")][Authorize(Policy="Permission:courses.manage")] public async Task<IActionResult> RenameSubject(Guid id,[FromBody]string name,CancellationToken ct)=>Ok(await _service.RenameSubject(id,name,ct));
 [HttpPatch("subjects/{id:guid}/enabled")][Authorize(Policy="Permission:courses.manage")] public async Task<IActionResult> SetSubjectEnabled(Guid id,[FromBody]bool enabled,CancellationToken ct)=>Ok(await _service.SetSubjectEnabled(id,enabled,ct));
 [HttpPost("subjects/requests")][Authorize(Policy="Permission:courses.manage")] public async Task<IActionResult> RequestSubject(SubjectRequestRequest r,CancellationToken ct)=>Ok(await _service.RequestSubject(r,ct));
 [HttpGet("subjects/requests")][Authorize(Policy="Permission:courses.manage")] public async Task<IActionResult> SubjectRequests(CancellationToken ct)=>Ok(await _service.SubjectRequests(ct));
 [HttpPost("subjects/requests/{id:guid}/review")][Authorize(Roles="SuperAdmin")] public async Task<IActionResult> ReviewSubject(Guid id,ReviewSubjectRequest r,CancellationToken ct){await _service.ReviewSubject(id,r,ct);return NoContent();}
 [HttpGet("guardians")][Authorize(Policy="Permission:students.read")] public async Task<IActionResult> Guardians(CancellationToken ct)=>Ok(await _service.Guardians(ct));
 [HttpPost("guardians")][Authorize(Policy="Permission:students.manage")] public async Task<IActionResult> CreateGuardian(GuardianRequest r,CancellationToken ct)=>Ok(await _service.CreateGuardian(r,ct));
 [HttpGet("students/{studentId:guid}/guardians")][Authorize(Policy="Permission:students.read")] public async Task<IActionResult> StudentGuardians(Guid studentId,CancellationToken ct)=>Ok(await _service.StudentGuardians(studentId,ct));
 [HttpPost("students/{studentId:guid}/guardians")][Authorize(Policy="Permission:students.manage")] public async Task<IActionResult> LinkGuardian(Guid studentId,LinkGuardianRequest r,CancellationToken ct)=>Ok(await _service.LinkGuardian(studentId,r,ct));
 [HttpPost("guardian-links/{id:guid}/approve")][Authorize(Policy="Permission:students.manage")] public async Task<IActionResult> ApproveGuardianLink(Guid id,CancellationToken ct)=>Ok(await _service.ApproveGuardianLink(id,ct));
 [HttpGet("students/{studentId:guid}/transfers")][Authorize(Policy="Permission:enrollments.read")] public async Task<IActionResult> StudentTransfers(Guid studentId,CancellationToken ct)=>Ok(await _service.StudentTransfers(studentId,ct));
 [HttpPost("students/{studentId:guid}/transfers")][Authorize(Policy="Permission:enrollments.manage")] public async Task<IActionResult> TransferStudent(Guid studentId,TransferStudentRequest r,CancellationToken ct)=>Ok(await _service.TransferStudent(studentId,r,ct));
}
