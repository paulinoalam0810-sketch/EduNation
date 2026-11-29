using EduNation.Application.Abstractions.Persistence;
using EduNation.Application.Exceptions;
using EduNation.Domain.Entities;
namespace EduNation.Application.Attendances;
public sealed class CreateAttendanceSessionUseCase
{
    private readonly IAttendanceSessionRepository _repository;
    private readonly ICourseSectionRepository _sections;
    private readonly IAcademicPeriodRepository _academicPeriods;

    public CreateAttendanceSessionUseCase(
        IAttendanceSessionRepository repository,
        ICourseSectionRepository sections,
        IAcademicPeriodRepository academicPeriods)
    {
        _repository = repository;
        _sections = sections;
        _academicPeriods = academicPeriods;
    }

    public async Task<AttendanceSessionResponse> ExecuteAsync(
        AttendanceSessionRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var section = await _sections.GetByIdAsync(request.CourseSectionId, cancellationToken);
        if (section is null)
            throw new NotFoundException("Course section not found or inactive.");

        var academicPeriod = await _academicPeriods.GetByIdAsync(section.AcademicPeriodId, cancellationToken);
        if (academicPeriod is null)
            throw new NotFoundException("Academic period not found or inactive.");

        if (request.SessionDate < academicPeriod.StartDate || request.SessionDate > academicPeriod.EndDate)
            throw new ConflictException("Attendance sessions must fall within the course section's academic period.");

        var session = new AttendanceSession(request.CourseSectionId, request.SessionDate, request.StartTime, request.Topic);
        var created = await _repository.AddAsync(session, cancellationToken);
        return ToResponse(created);
    }

    internal static AttendanceSessionResponse ToResponse(AttendanceSession session) => new()
    {
        Id = session.Id,
        CourseSectionId = session.CourseSectionId,
        SessionDate = session.SessionDate,
        StartTime = session.StartTime,
        Topic = session.Topic,
        CreatedAt = session.CreatedAt
    };
}
public sealed class GetAttendanceSessionsBySectionAndDateUseCase
{
    private readonly IAttendanceSessionRepository _repository;
    public GetAttendanceSessionsBySectionAndDateUseCase(IAttendanceSessionRepository repository)=>_repository=repository;
    public async Task<IReadOnlyList<AttendanceSessionResponse>> ExecuteAsync(Guid sectionId,DateOnly date,CancellationToken cancellationToken)
        => (await _repository.GetBySectionAndDateAsync(sectionId,date,cancellationToken)).Select(CreateAttendanceSessionUseCase.ToResponse).ToArray();
}
