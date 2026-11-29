namespace EduNation.Application.InstitutionReports;

public sealed record AcademicPeriodAttendanceOverview(
    Guid AcademicPeriodId,
    int ActiveCourseSections,
    int ActiveEnrollments,
    int TotalAttendanceRecords,
    int Present,
    int Absent,
    int Late,
    int Excused,
    decimal? AttendanceRate);
