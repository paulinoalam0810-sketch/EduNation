using EduNation.Domain.Entities;

namespace EduNation.Application.CourseSchedules;

public sealed record CourseScheduleRequest(
    Guid CourseSectionId,
    DayOfWeek DayOfWeek,
    TimeOnly StartTime,
    TimeOnly EndTime,
    Guid? CampusId,
    string? Location,
    ScheduleDeliveryMode DeliveryMode);

public sealed record CourseScheduleResponse(
    Guid Id,
    Guid CourseSectionId,
    string CourseName,
    string SectionCode,
    string? SectionName,
    Guid AcademicPeriodId,
    string AcademicPeriodName,
    Guid? TeacherId,
    string? TeacherName,
    Guid? CampusId,
    string? CampusName,
    DayOfWeek DayOfWeek,
    TimeOnly StartTime,
    TimeOnly EndTime,
    string? Location,
    ScheduleDeliveryMode DeliveryMode,
    bool IsActive);

public sealed record MyAcademicScheduleSummary(
    Guid CourseSectionId,
    string CourseName,
    string SectionCode,
    string? SectionName,
    string AcademicPeriodName,
    DayOfWeek DayOfWeek,
    TimeOnly StartTime,
    TimeOnly EndTime,
    string? CampusName,
    string? Location,
    ScheduleDeliveryMode DeliveryMode);
