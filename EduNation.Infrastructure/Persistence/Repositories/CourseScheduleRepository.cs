using System.Data;
using EduNation.Application.Abstractions.Persistence;
using EduNation.Application.CourseSchedules;
using EduNation.Application.Exceptions;
using EduNation.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EduNation.Infrastructure.Persistence.Repositories;

public sealed class CourseScheduleRepository : ICourseScheduleRepository
{
    private readonly ApplicationDbContext _db;

    public CourseScheduleRepository(ApplicationDbContext db) => _db = db;

    public Task<CourseSchedule?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
        => _db.CourseSchedules.FirstOrDefaultAsync(item => item.Id == id && item.IsActive, cancellationToken);

    public Task<bool> IsActiveCourseSectionAsync(Guid courseSectionId, CancellationToken cancellationToken)
        => (from section in _db.CourseSections
            join period in _db.AcademicPeriods on section.AcademicPeriodId equals period.Id
            where section.Id == courseSectionId && section.IsActive && period.IsActive
            select section.Id).AnyAsync(cancellationToken);

    public Task<bool> IsActiveCampusAsync(Guid campusId, CancellationToken cancellationToken)
        => _db.Campuses.AnyAsync(item => item.Id == campusId && item.IsActive, cancellationToken);

    public async Task<IReadOnlyList<CourseScheduleResponse>> GetAllAsync(CancellationToken cancellationToken)
        => await (
            from schedule in _db.CourseSchedules.AsNoTracking()
            join section in _db.CourseSections.AsNoTracking() on schedule.CourseSectionId equals section.Id
            join course in _db.Courses.AsNoTracking() on section.CourseId equals course.Id
            join period in _db.AcademicPeriods.AsNoTracking() on section.AcademicPeriodId equals period.Id
            join teacherItem in _db.Teachers.AsNoTracking() on section.TeacherId equals teacherItem.Id into teacherGroup
            from teacher in teacherGroup.DefaultIfEmpty()
            join campusItem in _db.Campuses.AsNoTracking() on schedule.CampusId equals (Guid?)campusItem.Id into campusGroup
            from campus in campusGroup.DefaultIfEmpty()
            where schedule.IsActive && section.IsActive && period.IsActive
            orderby schedule.DayOfWeek, schedule.StartTime, course.Name, section.Code
            select new CourseScheduleResponse(
                schedule.Id,
                section.Id,
                course.Name,
                section.Code,
                section.Name,
                period.Id,
                period.Name,
                section.TeacherId,
                teacher == null ? null : teacher.FirstName + " " + teacher.LastName,
                schedule.CampusId,
                campus == null ? null : campus.Name,
                schedule.DayOfWeek,
                schedule.StartTime,
                schedule.EndTime,
                schedule.Location,
                schedule.DeliveryMode,
                schedule.IsActive))
            .ToListAsync(cancellationToken);

    public async Task AddAsync(CourseSchedule schedule, CancellationToken cancellationToken)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        try
        {
            if (schedule.CampusId.HasValue && !await IsActiveCampusAsync(schedule.CampusId.Value, cancellationToken))
                throw new NotFoundException("Active campus was not found.");
            if (await HasConflictAsync(schedule, cancellationToken))
                throw new ConflictException("The selected time conflicts with another class for this section, teacher or location.");

            _db.CourseSchedules.Add(schedule);
            await _db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task UpdateAsync(CourseSchedule schedule, CancellationToken cancellationToken)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        try
        {
            if (schedule.IsActive && schedule.CampusId.HasValue
                && !await IsActiveCampusAsync(schedule.CampusId.Value, cancellationToken))
                throw new NotFoundException("Active campus was not found.");
            if (schedule.IsActive && await HasConflictAsync(schedule, cancellationToken))
                throw new ConflictException("The selected time conflicts with another class for this section, teacher or location.");

            await _db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    private async Task<bool> HasConflictAsync(CourseSchedule schedule, CancellationToken cancellationToken)
    {
        var target = await (
            from section in _db.CourseSections.AsNoTracking()
            join period in _db.AcademicPeriods.AsNoTracking() on section.AcademicPeriodId equals period.Id
            where section.Id == schedule.CourseSectionId && section.IsActive && period.IsActive
            select new { section.TeacherId, period.StartDate, period.EndDate })
            .SingleOrDefaultAsync(cancellationToken);

        if (target is null)
            throw new NotFoundException("Active course section or academic period was not found.");

        var query =
            from existing in _db.CourseSchedules.AsNoTracking()
            join section in _db.CourseSections.AsNoTracking() on existing.CourseSectionId equals section.Id
            join period in _db.AcademicPeriods.AsNoTracking() on section.AcademicPeriodId equals period.Id
            where existing.IsActive
                && existing.Id != schedule.Id
                && section.IsActive
                && period.IsActive
                && existing.DayOfWeek == schedule.DayOfWeek
                && existing.StartTime < schedule.EndTime
                && existing.EndTime > schedule.StartTime
                && period.StartDate <= target.EndDate
                && period.EndDate >= target.StartDate
                && (
                    existing.CourseSectionId == schedule.CourseSectionId
                    || (target.TeacherId.HasValue && section.TeacherId == target.TeacherId)
                    || (schedule.Location != null
                        && existing.Location != null
                        && existing.CampusId == schedule.CampusId
                        && existing.Location.ToUpper() == schedule.Location.ToUpper()))
            select existing.Id;

        return await query.AnyAsync(cancellationToken);
    }
}
