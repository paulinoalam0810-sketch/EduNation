using EduNation.Application.Abstractions.Persistence;
using EduNation.Domain.Entities;

namespace EduNation.Application.Institutions;

public sealed class GetInstitutionUsersUseCase
{
    private readonly IInstitutionRepository _repository;

    public GetInstitutionUsersUseCase(IInstitutionRepository repository) => _repository = repository;

    public Task<IReadOnlyList<UserInstitution>?> ExecuteAsync(Guid institutionId, CancellationToken cancellationToken)
        => _repository.GetUsersAsync(institutionId, cancellationToken);
}
