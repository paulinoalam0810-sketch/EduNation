using EduNation.Application.Abstractions.Persistence;
using EduNation.Domain.Entities;

namespace EduNation.Application.Institutions;

public sealed class UpdateGlobalInstitutionUseCase
{
    private readonly IInstitutionRepository _repository;
    public UpdateGlobalInstitutionUseCase(IInstitutionRepository repository) => _repository = repository;

    public Task<Institution?> ExecuteAsync(Guid institutionId, string name, string actorUserId,
        string reason, CancellationToken cancellationToken)
    {
        Validate(institutionId, actorUserId, reason);
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 150)
            throw new ArgumentException("Institution name is required and cannot exceed 150 characters.", nameof(name));
        return _repository.UpdateGlobalAsync(institutionId, name, actorUserId, reason.Trim(), cancellationToken);
    }

    internal static void Validate(Guid institutionId, string actorUserId, string reason)
    {
        if (institutionId == Guid.Empty) throw new ArgumentException("Institution id is required.", nameof(institutionId));
        if (string.IsNullOrWhiteSpace(actorUserId)) throw new ArgumentException("Actor user id is required.", nameof(actorUserId));
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length < 10 || reason.Trim().Length > 500)
            throw new ArgumentException("A reason of 10 to 500 characters is required.", nameof(reason));
    }
}
