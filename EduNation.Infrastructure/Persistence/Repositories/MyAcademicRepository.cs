using EduNation.Application.Abstractions.Persistence;
using EduNation.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EduNation.Infrastructure.Persistence.Repositories;

public sealed class MyAcademicRepository : IMyAcademicRepository
{
    private readonly ApplicationDbContext _db;

    public MyAcademicRepository(ApplicationDbContext db) => _db = db;

    public Task<Student?> FindActiveStudentByEmailAsync(string email, CancellationToken cancellationToken)
        => _db.Students.AsNoTracking().SingleOrDefaultAsync(
            item => item.Email == email && item.IsActive, cancellationToken);

    public Task<Teacher?> FindActiveTeacherByEmailAsync(string email, CancellationToken cancellationToken)
        => _db.Teachers.AsNoTracking().SingleOrDefaultAsync(
            item => item.Email == email && item.IsActive, cancellationToken);

    public Task<Guardian?> FindActiveGuardianByEmailAsync(string email, CancellationToken cancellationToken)
        => _db.Guardians.AsNoTracking().SingleOrDefaultAsync(
            item => item.Email == email && item.IsActive, cancellationToken);

    public async Task<IReadOnlyList<MyAcademicSectionSummary>> GetStudentSectionsAsync(
        Guid studentId, CancellationToken cancellationToken)
        => await (
            from enrollment in _db.Enrollments.AsNoTracking()
            join section in _db.CourseSections.AsNoTracking() on enrollment.CourseSectionId equals section.Id
            join course in _db.Courses.AsNoTracking() on section.CourseId equals course.Id
            where enrollment.StudentId == studentId && enrollment.Status == EnrollmentStatus.Active
            orderby course.Name, section.Code
            select new MyAcademicSectionSummary(
                section.Id, section.Code, section.Name, course.Name, section.AcademicPeriodId))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<MyAcademicTeacherSectionSummary>> GetTeacherSectionsAsync(
        Guid teacherId, CancellationToken cancellationToken)
        => await (
            from section in _db.CourseSections.AsNoTracking()
            join course in _db.Courses.AsNoTracking() on section.CourseId equals course.Id
            where section.TeacherId == teacherId && section.IsActive
            orderby course.Name, section.Code
            select new MyAcademicTeacherSectionSummary(
                section.Id, section.Code, section.Name, course.Name, section.AcademicPeriodId, section.Capacity))
            .ToListAsync(cancellationToken);

    public Task<bool> HasActiveEnrollmentAsync(
        Guid studentId, Guid courseSectionId, CancellationToken cancellationToken)
        => _db.Enrollments.AnyAsync(item =>
            item.StudentId == studentId && item.CourseSectionId == courseSectionId
            && item.Status == EnrollmentStatus.Active, cancellationToken);

    public Task<bool> IsAssignedActiveSectionAsync(
        Guid teacherId, Guid courseSectionId, CancellationToken cancellationToken)
        => _db.CourseSections.AnyAsync(item =>
            item.Id == courseSectionId && item.TeacherId == teacherId && item.IsActive, cancellationToken);

    public Task<bool> HasActiveEnrollmentInSectionAsync(
        Guid enrollmentId, Guid courseSectionId, CancellationToken cancellationToken)
        => _db.Enrollments.AnyAsync(item =>
            item.Id == enrollmentId && item.CourseSectionId == courseSectionId
            && item.Status == EnrollmentStatus.Active, cancellationToken);

    public Task<bool> HasActiveEvaluationInSectionAsync(
        Guid evaluationId, Guid courseSectionId, CancellationToken cancellationToken)
        => _db.Evaluations.AnyAsync(item =>
            item.Id == evaluationId && item.CourseSectionId == courseSectionId && item.IsActive,
            cancellationToken);

    public async Task<IReadOnlyList<MyAcademicGuardianStudentSummary>> GetApprovedGuardianStudentsAsync(
        Guid guardianId, CancellationToken cancellationToken)
        => await (
            from link in _db.StudentGuardians.AsNoTracking()
            join student in _db.Students.AsNoTracking() on link.StudentId equals student.Id
            where link.GuardianId == guardianId && link.IsApproved && student.IsActive
            orderby student.LastName, student.FirstName
            select new MyAcademicGuardianStudentSummary(
                student.Id, student.FirstName, student.LastName, link.Relationship, link.IsPrimary))
            .ToListAsync(cancellationToken);

    public Task<bool> HasApprovedGuardianLinkAsync(
        Guid guardianId, Guid studentId, CancellationToken cancellationToken)
        => _db.StudentGuardians.AnyAsync(item =>
            item.GuardianId == guardianId && item.StudentId == studentId && item.IsApproved,
            cancellationToken);

    public Task<bool> HasPermissionAsync(
        string userId, Guid institutionId, string permissionCode, CancellationToken cancellationToken)
        => (
            from assignment in _db.UserInstitutionRoles
            join role in _db.InstitutionRoles on assignment.InstitutionRoleId equals role.Id
            join rolePermission in _db.InstitutionRolePermissions on role.Id equals rolePermission.InstitutionRoleId
            where assignment.UserId == userId
                && assignment.InstitutionId == institutionId
                && role.InstitutionId == institutionId
                && role.IsActive
                && rolePermission.InstitutionId == institutionId
                && rolePermission.PermissionCode == permissionCode
            select role.Id).AnyAsync(cancellationToken);
}
