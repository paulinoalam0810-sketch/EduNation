using EduNation.Application.Abstractions.Persistence;
using EduNation.Domain.Entities;

namespace EduNation.Application.Institutions;

public sealed class GetInstitutionByIdUseCase
{
    private readonly IInstitutionRepository _repository;

    public GetInstitutionByIdUseCase(IInstitutionRepository repository) => _repository = repository;

    public Task<Institution?> ExecuteAsync(Guid institutionId, CancellationToken cancellationToken)
        => _repository.GetActiveByIdAsync(institutionId, cancellationToken);
}
