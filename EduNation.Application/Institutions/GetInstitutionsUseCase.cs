using EduNation.Application.Abstractions.Persistence;
using EduNation.Domain.Entities;

namespace EduNation.Application.Institutions;

public sealed class GetInstitutionsUseCase
{
    private readonly IInstitutionRepository _repository;

    public GetInstitutionsUseCase(IInstitutionRepository repository) => _repository = repository;

    public Task<IReadOnlyList<Institution>> ExecuteAsync(Guid? institutionId, CancellationToken cancellationToken)
        => _repository.GetActiveAsync(institutionId, cancellationToken);
}
