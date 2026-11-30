using EduNation.Domain.Entities;
using EduNation.Application.CourseSchedules;

namespace EduNation.Application.Abstractions.Persistence;

public interface IMyAcademicRepository
{
    Task<Student?> FindActiveStudentByEmailAsync(string email, CancellationToken cancellationToken);
    Task<Teacher?> FindActiveTeacherByEmailAsync(string email, CancellationToken cancellationToken);
    Task<Guardian?> FindActiveGuardianByEmailAsync(string email, CancellationToken cancellationToken);
    Task<IReadOnlyList<MyAcademicSectionSummary>> GetStudentSectionsAsync(Guid studentId, CancellationToken cancellationToken);
    Task<IReadOnlyList<MyAcademicScheduleSummary>> GetStudentScheduleAsync(Guid studentId, CancellationToken cancellationToken);
    Task<IReadOnlyList<MyAcademicTeacherSectionSummary>> GetTeacherSectionsAsync(Guid teacherId, CancellationToken cancellationToken);
    Task<IReadOnlyList<MyAcademicScheduleSummary>> GetTeacherScheduleAsync(Guid teacherId, CancellationToken cancellationToken);
    Task<bool> HasActiveEnrollmentAsync(Guid studentId, Guid courseSectionId, CancellationToken cancellationToken);
    Task<IReadOnlyList<MyAcademicRosterStudentSummary>> GetActiveSectionRosterAsync(Guid courseSectionId, CancellationToken cancellationToken);
    Task<bool> IsAssignedActiveSectionAsync(Guid teacherId, Guid courseSectionId, CancellationToken cancellationToken);
    Task<bool> HasActiveEnrollmentInSectionAsync(Guid enrollmentId, Guid courseSectionId, CancellationToken cancellationToken);
    Task<bool> HasActiveEvaluationInSectionAsync(Guid evaluationId, Guid courseSectionId, CancellationToken cancellationToken);
    Task<IReadOnlyList<MyAcademicGuardianStudentSummary>> GetApprovedGuardianStudentsAsync(Guid guardianId, CancellationToken cancellationToken);
    Task<bool> HasApprovedGuardianLinkAsync(Guid guardianId, Guid studentId, CancellationToken cancellationToken);
}
