using EduNation.Application.Abstractions.Persistence;
using EduNation.Application.Exceptions;
using EduNation.Domain.Entities;

namespace EduNation.Application.CourseSchedules;

public sealed class CourseScheduleService
{
    private readonly ICourseScheduleRepository _repository;

    public CourseScheduleService(ICourseScheduleRepository repository) => _repository = repository;

    public Task<IReadOnlyList<CourseScheduleResponse>> GetAllAsync(CancellationToken cancellationToken)
        => _repository.GetAllAsync(cancellationToken);

    public async Task<CourseScheduleResponse> CreateAsync(
        CourseScheduleRequest request, CancellationToken cancellationToken)
    {
        await ValidateReferencesAsync(request, cancellationToken);
        var schedule = new CourseSchedule(
            request.CourseSectionId, request.DayOfWeek, request.StartTime, request.EndTime,
            request.CampusId, request.Location, request.DeliveryMode);
        await _repository.AddAsync(schedule, cancellationToken);
        return (await _repository.GetAllAsync(cancellationToken))
            .Single(item => item.Id == schedule.Id);
    }

    public async Task<CourseScheduleResponse> UpdateAsync(
        Guid scheduleId, CourseScheduleRequest request, CancellationToken cancellationToken)
    {
        var schedule = await _repository.GetByIdAsync(scheduleId, cancellationToken)
            ?? throw new NotFoundException("Course schedule was not found.");
        await ValidateReferencesAsync(request, cancellationToken);
        schedule.Update(
            request.CourseSectionId, request.DayOfWeek, request.StartTime, request.EndTime,
            request.CampusId, request.Location, request.DeliveryMode);
        await _repository.UpdateAsync(schedule, cancellationToken);
        return (await _repository.GetAllAsync(cancellationToken))
            .Single(item => item.Id == schedule.Id);
    }

    public async Task DeactivateAsync(Guid scheduleId, CancellationToken cancellationToken)
    {
        var schedule = await _repository.GetByIdAsync(scheduleId, cancellationToken)
            ?? throw new NotFoundException("Course schedule was not found.");
        schedule.Deactivate();
        await _repository.UpdateAsync(schedule, cancellationToken);
    }

    private async Task ValidateReferencesAsync(
        CourseScheduleRequest request, CancellationToken cancellationToken)
    {
        if (!await _repository.IsActiveCourseSectionAsync(request.CourseSectionId, cancellationToken))
            throw new NotFoundException("Active course section was not found.");

        if (request.CampusId.HasValue
            && !await _repository.IsActiveCampusAsync(request.CampusId.Value, cancellationToken))
            throw new NotFoundException("Active campus was not found.");
    }
}
