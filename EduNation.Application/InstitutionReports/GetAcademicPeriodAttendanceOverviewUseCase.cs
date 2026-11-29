using EduNation.Application.Abstractions.Persistence;

namespace EduNation.Application.InstitutionReports;

public sealed class GetAcademicPeriodAttendanceOverviewUseCase
{
    private readonly IInstitutionAcademicReportRepository _repository;

    public GetAcademicPeriodAttendanceOverviewUseCase(IInstitutionAcademicReportRepository repository)
        => _repository = repository;

    public Task<AcademicPeriodAttendanceOverview?> ExecuteAsync(Guid academicPeriodId, CancellationToken cancellationToken)
    {
        if (academicPeriodId == Guid.Empty)
            throw new ArgumentException("Academic period id cannot be empty.", nameof(academicPeriodId));

        return _repository.GetAttendanceOverviewAsync(academicPeriodId, cancellationToken);
    }
}
