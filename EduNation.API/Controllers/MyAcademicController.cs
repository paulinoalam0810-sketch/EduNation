using System.Security.Claims;
using EduNation.Application.Abstractions.Persistence;
using EduNation.Application.Attendances;
using EduNation.Application.Grades;
using EduNation.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EduNation.API.Controllers;

/// <summary>
/// Self-service academic endpoints. The target student/teacher/guardian is always
/// resolved from the authenticated, email-confirmed Identity account, never from a caller-supplied identity.
/// </summary>
[ApiController]
[Route("api/my-academic")]
[Authorize]
public sealed class MyAcademicController : ControllerBase
{
    private readonly IMyAcademicRepository _repository;
    private readonly GetStudentSectionResultUseCase _studentResults;
    private readonly GetStudentAttendanceSummaryUseCase _studentAttendance;
    private readonly GetCourseSectionAcademicReportUseCase _sectionReport;
    private readonly GetCourseSectionAttendanceSummaryUseCase _sectionAttendance;
    private readonly CreateAttendanceUseCase _createAttendance;
    private readonly CreateGradeUseCase _createGrade;
    private readonly GetEvaluationsByCourseSectionUseCase _sectionEvaluations;

    public MyAcademicController(
        IMyAcademicRepository repository,
        GetStudentSectionResultUseCase studentResults,
        GetStudentAttendanceSummaryUseCase studentAttendance,
        GetCourseSectionAcademicReportUseCase sectionReport,
        GetCourseSectionAttendanceSummaryUseCase sectionAttendance,
        CreateAttendanceUseCase createAttendance,
        CreateGradeUseCase createGrade,
        GetEvaluationsByCourseSectionUseCase sectionEvaluations)
    {
        _repository = repository;
        _studentResults = studentResults;
        _studentAttendance = studentAttendance;
        _sectionReport = sectionReport;
        _sectionAttendance = sectionAttendance;
        _createAttendance = createAttendance;
        _createGrade = createGrade;
        _sectionEvaluations = sectionEvaluations;
    }

    [HttpGet("student/sections")]
    public async Task<IActionResult> GetMyStudentSections(CancellationToken cancellationToken)
    {
        if (!User.IsInRole("Student")) return Forbid();
        var student = await FindStudentAsync(cancellationToken);
        if (student is null) return NotFound();

        var sections = await _repository.GetStudentSectionsAsync(student.Id, cancellationToken);

        return Ok(sections);
    }

    [HttpGet("student/schedule")]
    public async Task<IActionResult> GetMyStudentSchedule(CancellationToken cancellationToken)
    {
        if (!User.IsInRole("Student")) return Forbid();
        var student = await FindStudentAsync(cancellationToken);
        if (student is null) return NotFound();
        return Ok(await _repository.GetStudentScheduleAsync(student.Id, cancellationToken));
    }

    [HttpGet("student/sections/{courseSectionId:guid}/results")]
    public async Task<IActionResult> GetMyResults(Guid courseSectionId, CancellationToken cancellationToken)
    {
        if (!User.IsInRole("Student")) return Forbid();
        var student = await FindStudentAsync(cancellationToken);
        if (student is null) return NotFound();

        var isEnrolled = await _repository.HasActiveEnrollmentAsync(student.Id, courseSectionId, cancellationToken);
        if (!isEnrolled) return NotFound();

        return Ok(await _studentResults.ExecuteAsync(student.Id, courseSectionId, cancellationToken));
    }

    [HttpGet("student/sections/{courseSectionId:guid}/attendance")]
    public async Task<IActionResult> GetMyAttendance(Guid courseSectionId, CancellationToken cancellationToken)
    {
        if (!User.IsInRole("Student")) return Forbid();
        var student = await FindStudentAsync(cancellationToken);
        if (student is null) return NotFound();

        var isEnrolled = await _repository.HasActiveEnrollmentAsync(student.Id, courseSectionId, cancellationToken);
        if (!isEnrolled) return NotFound();

        return Ok(await _studentAttendance.ExecuteAsync(student.Id, courseSectionId, cancellationToken));
    }

    [HttpGet("teacher/sections")]
    public async Task<IActionResult> GetMyTeacherSections(CancellationToken cancellationToken)
    {
        if (!User.IsInRole("Teacher")) return Forbid();
        var teacher = await FindTeacherAsync(cancellationToken);
        if (teacher is null) return NotFound();

        var sections = await _repository.GetTeacherSectionsAsync(teacher.Id, cancellationToken);

        return Ok(sections);
    }

    [HttpGet("teacher/schedule")]
    public async Task<IActionResult> GetMyTeacherSchedule(CancellationToken cancellationToken)
    {
        if (!User.IsInRole("Teacher")) return Forbid();
        var teacher = await FindTeacherAsync(cancellationToken);
        if (teacher is null) return NotFound();
        return Ok(await _repository.GetTeacherScheduleAsync(teacher.Id, cancellationToken));
    }

    [HttpGet("teacher/sections/{courseSectionId:guid}/roster")]
    public async Task<IActionResult> GetMySectionRoster(Guid courseSectionId, CancellationToken cancellationToken)
    {
        if (!User.IsInRole("Teacher")) return Forbid();
        var teacher = await FindTeacherAsync(cancellationToken);
        if (teacher is null) return NotFound();
        if (!await IsAssignedSectionAsync(teacher.Id, courseSectionId, cancellationToken))
            return NotFound();
        // The teacher's active section assignment is the scope boundary for this self-service route.
        return Ok(await _repository.GetActiveSectionRosterAsync(courseSectionId, cancellationToken));
    }

    [HttpGet("teacher/sections/{courseSectionId:guid}/report")]
    public async Task<IActionResult> GetMySectionReport(Guid courseSectionId, CancellationToken cancellationToken)
    {
        if (!User.IsInRole("Teacher")) return Forbid();
        var teacher = await FindTeacherAsync(cancellationToken);
        if (teacher is null) return NotFound();

        var assigned = await _repository.IsAssignedActiveSectionAsync(teacher.Id, courseSectionId, cancellationToken);
        if (!assigned) return NotFound();

        var grades = await _sectionReport.ExecuteAsync(courseSectionId, cancellationToken);
        var attendance = await _sectionAttendance.ExecuteAsync(courseSectionId, cancellationToken);
        return Ok(new { grades, attendance });
    }

    [HttpGet("teacher/sections/{courseSectionId:guid}/evaluations")]
    public async Task<IActionResult> GetMySectionEvaluations(Guid courseSectionId, CancellationToken cancellationToken)
    {
        if (!User.IsInRole("Teacher")) return Forbid();
        var teacher = await FindTeacherAsync(cancellationToken);
        if (teacher is null) return NotFound();
        if (!await IsAssignedSectionAsync(teacher.Id, courseSectionId, cancellationToken))
            return NotFound();

        return Ok(await _sectionEvaluations.ExecuteAsync(courseSectionId, cancellationToken));
    }

    [HttpPost("teacher/sections/{courseSectionId:guid}/attendance")]
    public async Task<IActionResult> CreateAttendanceForAssignedSection(
        Guid courseSectionId, AttendanceRequest request, CancellationToken cancellationToken)
    {
        if (!User.IsInRole("Teacher")) return Forbid();
        var teacher = await FindTeacherAsync(cancellationToken);
        if (teacher is null) return NotFound();
        if (!await IsAssignedSectionAsync(teacher.Id, courseSectionId, cancellationToken))
            return NotFound();
        var enrollmentMatches = await _repository.HasActiveEnrollmentInSectionAsync(
            request.EnrollmentId, courseSectionId, cancellationToken);
        if (!enrollmentMatches) return NotFound();

        var result = await _createAttendance.ExecuteAsync(request, cancellationToken);
        return Created("/api/my-academic/teacher/sections/" + courseSectionId + "/attendance", result);
    }

    [HttpPost("teacher/sections/{courseSectionId:guid}/grades")]
    public async Task<IActionResult> CreateGradeForAssignedSection(
        Guid courseSectionId, GradeRequest request, CancellationToken cancellationToken)
    {
        if (!User.IsInRole("Teacher")) return Forbid();
        var teacher = await FindTeacherAsync(cancellationToken);
        if (teacher is null) return NotFound();
        if (!await IsAssignedSectionAsync(teacher.Id, courseSectionId, cancellationToken))
            return NotFound();
        var evaluationMatches = await _repository.HasActiveEvaluationInSectionAsync(request.EvaluationId, courseSectionId, cancellationToken);
        var enrollmentMatches = await _repository.HasActiveEnrollmentInSectionAsync(
            request.EnrollmentId, courseSectionId, cancellationToken);
        if (!evaluationMatches || !enrollmentMatches) return NotFound();

        var result = await _createGrade.ExecuteAsync(request, cancellationToken);
        return Created("/api/my-academic/teacher/sections/" + courseSectionId + "/grades", result);
    }

    [HttpGet("guardian/students")]
    public async Task<IActionResult> GetMyLinkedStudents(CancellationToken cancellationToken)
    {
        if (!(User.IsInRole("Tutor") || User.IsInRole("Guardian"))) return Forbid();
        var guardian = await FindGuardianAsync(cancellationToken);
        if (guardian is null) return NotFound();

        var students = await _repository.GetApprovedGuardianStudentsAsync(guardian.Id, cancellationToken);

        return Ok(students);
    }

    [HttpGet("guardian/students/{studentId:guid}/sections")]
    public async Task<IActionResult> GetLinkedStudentSections(
        Guid studentId, CancellationToken cancellationToken)
    {
        if (!(User.IsInRole("Tutor") || User.IsInRole("Guardian"))) return Forbid();
        var guardian = await FindGuardianAsync(cancellationToken);
        if (guardian is null) return NotFound();

        if (!await HasApprovedGuardianLinkAsync(guardian.Id, studentId, cancellationToken))
            return NotFound();

        return Ok(await _repository.GetStudentSectionsAsync(studentId, cancellationToken));
    }

    [HttpGet("guardian/students/{studentId:guid}/schedule")]
    public async Task<IActionResult> GetLinkedStudentSchedule(
        Guid studentId, CancellationToken cancellationToken)
    {
        if (!(User.IsInRole("Tutor") || User.IsInRole("Guardian"))) return Forbid();
        var guardian = await FindGuardianAsync(cancellationToken);
        if (guardian is null) return NotFound();
        if (!await HasApprovedGuardianLinkAsync(guardian.Id, studentId, cancellationToken))
            return NotFound();
        return Ok(await _repository.GetStudentScheduleAsync(studentId, cancellationToken));
    }

    [HttpGet("guardian/students/{studentId:guid}/sections/{courseSectionId:guid}/results")]
    public async Task<IActionResult> GetLinkedStudentResults(
        Guid studentId, Guid courseSectionId, CancellationToken cancellationToken)
    {
        if (!(User.IsInRole("Tutor") || User.IsInRole("Guardian"))) return Forbid();
        var guardian = await FindGuardianAsync(cancellationToken);
        if (guardian is null) return NotFound();

        if (!await HasApprovedGuardianLinkAsync(guardian.Id, studentId, cancellationToken))
            return NotFound();

        var isEnrolled = await _repository.HasActiveEnrollmentAsync(studentId, courseSectionId, cancellationToken);
        if (!isEnrolled) return NotFound();

        return Ok(await _studentResults.ExecuteAsync(studentId, courseSectionId, cancellationToken));
    }

    [HttpGet("guardian/students/{studentId:guid}/sections/{courseSectionId:guid}/attendance")]
    public async Task<IActionResult> GetLinkedStudentAttendance(
        Guid studentId, Guid courseSectionId, CancellationToken cancellationToken)
    {
        if (!(User.IsInRole("Tutor") || User.IsInRole("Guardian"))) return Forbid();
        var guardian = await FindGuardianAsync(cancellationToken);
        if (guardian is null) return NotFound();

        if (!await HasApprovedGuardianLinkAsync(guardian.Id, studentId, cancellationToken))
            return NotFound();

        var isEnrolled = await _repository.HasActiveEnrollmentAsync(studentId, courseSectionId, cancellationToken);
        if (!isEnrolled) return NotFound();

        return Ok(await _studentAttendance.ExecuteAsync(studentId, courseSectionId, cancellationToken));
    }

    private async Task<Student?> FindStudentAsync(CancellationToken cancellationToken)
    {
        var email = CurrentEmail();
        return email is null ? null : await _repository.FindActiveStudentByEmailAsync(email, cancellationToken);
    }

    private async Task<Teacher?> FindTeacherAsync(CancellationToken cancellationToken)
    {
        var email = CurrentEmail();
        return email is null ? null : await _repository.FindActiveTeacherByEmailAsync(email, cancellationToken);
    }

    private async Task<Guardian?> FindGuardianAsync(CancellationToken cancellationToken)
    {
        var email = CurrentEmail();
        return email is null ? null : await _repository.FindActiveGuardianByEmailAsync(email, cancellationToken);
    }

    private async Task<bool> HasApprovedGuardianLinkAsync(
        Guid guardianId, Guid studentId, CancellationToken cancellationToken)
        => await _repository.HasApprovedGuardianLinkAsync(guardianId, studentId, cancellationToken);

    private Task<bool> IsAssignedSectionAsync(
        Guid teacherId, Guid courseSectionId, CancellationToken cancellationToken)
        => _repository.IsAssignedActiveSectionAsync(teacherId, courseSectionId, cancellationToken);

    private string? CurrentEmail()
    {
        var email = User.FindFirstValue(ClaimTypes.Email)?.Trim().ToLowerInvariant();
        return string.IsNullOrWhiteSpace(email) ? null : email;
    }
}
