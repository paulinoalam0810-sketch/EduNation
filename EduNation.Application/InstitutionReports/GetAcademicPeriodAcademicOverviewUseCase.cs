using EduNation.Application.Abstractions.Persistence;

namespace EduNation.Application.InstitutionReports;

public sealed class GetAcademicPeriodAcademicOverviewUseCase
{
    private readonly IInstitutionAcademicReportRepository _repository;

    public GetAcademicPeriodAcademicOverviewUseCase(IInstitutionAcademicReportRepository repository)
        => _repository = repository;

    public Task<AcademicPeriodAcademicOverview?> ExecuteAsync(Guid academicPeriodId, CancellationToken cancellationToken)
    {
        if (academicPeriodId == Guid.Empty)
            throw new ArgumentException("Academic period id cannot be empty.", nameof(academicPeriodId));

        return _repository.GetAcademicOverviewAsync(academicPeriodId, cancellationToken);
    }
}
