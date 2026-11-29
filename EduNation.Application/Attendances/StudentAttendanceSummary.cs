using EduNation.Application.Abstractions.Persistence;
using EduNation.Application.Exceptions;
using EduNation.Domain.Entities;

namespace EduNation.Application.Attendances;

public sealed class StudentAttendanceSummaryResponse
{
    public Guid StudentId { get; init; }
    public Guid CourseSectionId { get; init; }
    public int TotalRecords { get; init; }
    public int PresentCount { get; init; }
    public int AbsentCount { get; init; }
    public int LateCount { get; init; }
    public int ExcusedCount { get; init; }
    public decimal? AttendanceRate { get; init; }
}

public sealed class GetStudentAttendanceSummaryUseCase
{
    private readonly IAttendanceRepository _attendanceRepository;
    private readonly IEnrollmentRepository _enrollmentRepository;

    public GetStudentAttendanceSummaryUseCase(
        IAttendanceRepository attendanceRepository,
        IEnrollmentRepository enrollmentRepository)
    {
        _attendanceRepository = attendanceRepository;
        _enrollmentRepository = enrollmentRepository;
    }

    public async Task<StudentAttendanceSummaryResponse> ExecuteAsync(
        Guid studentId,
        Guid courseSectionId,
        CancellationToken cancellationToken)
    {
        if (studentId == Guid.Empty)
            throw new ArgumentException("Student id cannot be empty.", nameof(studentId));
        if (courseSectionId == Guid.Empty)
            throw new ArgumentException("Course section id cannot be empty.", nameof(courseSectionId));

        var enrollments = await _enrollmentRepository.GetByStudentAsync(studentId, cancellationToken);
        var enrollmentIds = enrollments
            .Where(enrollment => enrollment.CourseSectionId == courseSectionId)
            .Select(enrollment => enrollment.Id)
            .ToHashSet();

        if (enrollmentIds.Count == 0)
            throw new NotFoundException("Student enrollment in the requested course section was not found.");

        var records = enrollmentIds.Count == 0
            ? Array.Empty<Attendance>()
            : (await _attendanceRepository.GetByStudentIdAsync(studentId, cancellationToken))
                .Where(attendance => enrollmentIds.Contains(attendance.EnrollmentId))
                .ToArray();

        var present = records.Count(x => x.Status == AttendanceStatus.Present);
        var absent = records.Count(x => x.Status == AttendanceStatus.Absent);
        var late = records.Count(x => x.Status == AttendanceStatus.Late);
        var excused = records.Count(x => x.Status == AttendanceStatus.Excused);
        var rateDenominator = present + absent + late;

        return new StudentAttendanceSummaryResponse
        {
            StudentId = studentId,
            CourseSectionId = courseSectionId,
            TotalRecords = records.Length,
            PresentCount = present,
            AbsentCount = absent,
            LateCount = late,
            ExcusedCount = excused,
            AttendanceRate = rateDenominator == 0
                ? null
                : decimal.Round((decimal)(present + late) / rateDenominator * 100, 2)
        };
    }
}

public sealed class CourseSectionAttendanceSummaryResponse
{
    public Guid CourseSectionId { get; init; }
    public int ActiveEnrollmentCount { get; init; }
    public int TotalRecords { get; init; }
    public int PresentCount { get; init; }
    public int AbsentCount { get; init; }
    public int LateCount { get; init; }
    public int ExcusedCount { get; init; }
    public decimal? AttendanceRate { get; init; }
}

public sealed class GetCourseSectionAttendanceSummaryUseCase
{
    private readonly IAttendanceRepository _attendanceRepository;
    private readonly IEnrollmentRepository _enrollmentRepository;
    private readonly ICourseSectionRepository _courseSectionRepository;

    public GetCourseSectionAttendanceSummaryUseCase(
        IAttendanceRepository attendanceRepository,
        IEnrollmentRepository enrollmentRepository,
        ICourseSectionRepository courseSectionRepository)
    {
        _attendanceRepository = attendanceRepository;
        _enrollmentRepository = enrollmentRepository;
        _courseSectionRepository = courseSectionRepository;
    }

    public async Task<CourseSectionAttendanceSummaryResponse> ExecuteAsync(
        Guid courseSectionId,
        CancellationToken cancellationToken)
    {
        if (courseSectionId == Guid.Empty)
            throw new ArgumentException("Course section id cannot be empty.", nameof(courseSectionId));

        var section = await _courseSectionRepository.GetByIdAsync(courseSectionId, cancellationToken);
        if (section is null)
            throw new NotFoundException("Course section not found or inactive.");

        var enrollments = await _enrollmentRepository.GetByCourseSectionAsync(courseSectionId, cancellationToken);
        var records = await _attendanceRepository.GetByCourseSectionIdAsync(courseSectionId, cancellationToken);

        var present = records.Count(item => item.Status == AttendanceStatus.Present);
        var absent = records.Count(item => item.Status == AttendanceStatus.Absent);
        var late = records.Count(item => item.Status == AttendanceStatus.Late);
        var excused = records.Count(item => item.Status == AttendanceStatus.Excused);
        var denominator = present + absent + late;

        return new CourseSectionAttendanceSummaryResponse
        {
            CourseSectionId = courseSectionId,
            ActiveEnrollmentCount = enrollments.Count(item => item.Status == EnrollmentStatus.Active),
            TotalRecords = records.Count,
            PresentCount = present,
            AbsentCount = absent,
            LateCount = late,
            ExcusedCount = excused,
            AttendanceRate = denominator == 0
                ? null
                : decimal.Round((decimal)(present + late) / denominator * 100, 2)
        };
    }
}
