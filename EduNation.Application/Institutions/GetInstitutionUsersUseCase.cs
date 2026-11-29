using EduNation.Application.Abstractions.Persistence;

namespace EduNation.Application.Institutions;

public sealed class GetInstitutionUsersUseCase
{
    private readonly IInstitutionRepository _repository;

    public GetInstitutionUsersUseCase(IInstitutionRepository repository) => _repository = repository;

    public Task<IReadOnlyList<InstitutionMemberSummary>?> ExecuteAsync(
        Guid institutionId, CancellationToken cancellationToken)
        => _repository.GetUsersAsync(institutionId, cancellationToken);
}
