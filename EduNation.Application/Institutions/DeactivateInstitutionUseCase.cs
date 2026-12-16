using EduNation.Application.Abstractions.Persistence;

namespace EduNation.Application.Institutions;

public sealed class DeactivateInstitutionUseCase
{
    private readonly IInstitutionRepository _repository;
    public DeactivateInstitutionUseCase(IInstitutionRepository repository) => _repository = repository;

    public Task<bool> ExecuteAsync(Guid institutionId, string actorUserId, string reason, CancellationToken cancellationToken)
    {
        UpdateGlobalInstitutionUseCase.Validate(institutionId, actorUserId, reason);
        return _repository.DeactivateGlobalAsync(institutionId, actorUserId, reason.Trim(), cancellationToken);
    }
}
