using EduNation.Application.CourseSchedules;
using EduNation.Domain.Entities;

namespace EduNation.Application.Abstractions.Persistence;

public interface ICourseScheduleRepository
{
    Task<CourseSchedule?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<bool> IsActiveCourseSectionAsync(Guid courseSectionId, CancellationToken cancellationToken);
    Task<bool> IsActiveCampusAsync(Guid campusId, CancellationToken cancellationToken);
    Task<IReadOnlyList<CourseScheduleResponse>> GetAllAsync(CancellationToken cancellationToken);
    Task AddAsync(CourseSchedule schedule, CancellationToken cancellationToken);
    Task UpdateAsync(CourseSchedule schedule, CancellationToken cancellationToken);
}
