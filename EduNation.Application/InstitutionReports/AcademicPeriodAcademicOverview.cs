namespace EduNation.Application.InstitutionReports;

public sealed record AcademicPeriodAcademicOverview(
    Guid AcademicPeriodId,
    int ActiveCourseSections,
    int ActiveEnrollments,
    int ActiveStudents,
    int EnrollmentsWithPublishedGrades,
    int EnrollmentsPendingGrades,
    decimal? AverageResult,
    decimal? HighestResult,
    decimal? LowestResult);
