using EduNation.Application.InstitutionReports;

namespace EduNation.Application.Abstractions.Persistence;

public interface IInstitutionAcademicReportRepository
{
    Task<AcademicPeriodAcademicOverview?> GetAcademicOverviewAsync(Guid academicPeriodId, CancellationToken cancellationToken);
    Task<AcademicPeriodAttendanceOverview?> GetAttendanceOverviewAsync(Guid academicPeriodId, CancellationToken cancellationToken);
}
