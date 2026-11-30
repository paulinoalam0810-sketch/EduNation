using EduNation.Application.Abstractions.Persistence;
using EduNation.Application.CourseSchedules;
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

    public async Task<IReadOnlyList<MyAcademicScheduleSummary>> GetStudentScheduleAsync(
        Guid studentId, CancellationToken cancellationToken)
        => await (
            from schedule in _db.CourseSchedules.AsNoTracking()
            join section in _db.CourseSections.AsNoTracking() on schedule.CourseSectionId equals section.Id
            join course in _db.Courses.AsNoTracking() on section.CourseId equals course.Id
            join period in _db.AcademicPeriods.AsNoTracking() on section.AcademicPeriodId equals period.Id
            join campusItem in _db.Campuses.AsNoTracking() on schedule.CampusId equals (Guid?)campusItem.Id into campusGroup
            from campus in campusGroup.DefaultIfEmpty()
            where schedule.IsActive && section.IsActive && period.IsActive
                && _db.Enrollments.Any(enrollment => enrollment.StudentId == studentId
                    && enrollment.CourseSectionId == section.Id && enrollment.Status == EnrollmentStatus.Active)
            orderby schedule.DayOfWeek, schedule.StartTime, course.Name
            select new MyAcademicScheduleSummary(
                section.Id, course.Name, section.Code, section.Name, period.Name,
                schedule.DayOfWeek, schedule.StartTime, schedule.EndTime,
                campus == null ? null : campus.Name, schedule.Location, schedule.DeliveryMode))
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

    public async Task<IReadOnlyList<MyAcademicScheduleSummary>> GetTeacherScheduleAsync(
        Guid teacherId, CancellationToken cancellationToken)
        => await (
            from schedule in _db.CourseSchedules.AsNoTracking()
            join section in _db.CourseSections.AsNoTracking() on schedule.CourseSectionId equals section.Id
            join course in _db.Courses.AsNoTracking() on section.CourseId equals course.Id
            join period in _db.AcademicPeriods.AsNoTracking() on section.AcademicPeriodId equals period.Id
            join campusItem in _db.Campuses.AsNoTracking() on schedule.CampusId equals (Guid?)campusItem.Id into campusGroup
            from campus in campusGroup.DefaultIfEmpty()
            where schedule.IsActive && section.IsActive && period.IsActive && section.TeacherId == teacherId
            orderby schedule.DayOfWeek, schedule.StartTime, course.Name
            select new MyAcademicScheduleSummary(
                section.Id, course.Name, section.Code, section.Name, period.Name,
                schedule.DayOfWeek, schedule.StartTime, schedule.EndTime,
                campus == null ? null : campus.Name, schedule.Location, schedule.DeliveryMode))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<MyAcademicRosterStudentSummary>> GetActiveSectionRosterAsync(
        Guid courseSectionId, CancellationToken cancellationToken)
        => await (
            from enrollment in _db.Enrollments.AsNoTracking()
            join student in _db.Students.AsNoTracking() on enrollment.StudentId equals student.Id
            where enrollment.CourseSectionId == courseSectionId
                && enrollment.Status == EnrollmentStatus.Active && student.IsActive
            orderby student.LastName, student.FirstName
            select new MyAcademicRosterStudentSummary(
                enrollment.Id, student.Id, student.FirstName, student.LastName))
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
}
