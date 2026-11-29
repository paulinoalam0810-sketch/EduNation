using EduNation.Application.Abstractions.Persistence;
using EduNation.Domain.Entities;

namespace EduNation.Application.Institutions;

public sealed class CreateInstitutionUseCase
{
    private readonly IInstitutionRepository _repository;

    public CreateInstitutionUseCase(IInstitutionRepository repository) => _repository = repository;

    public async Task<Institution> ExecuteAsync(
        string name,
        string code,
        string actorUserId,
        string reason,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Institution name is required.", nameof(name));
        if (string.IsNullOrWhiteSpace(code))
            throw new ArgumentException("Institution code is required.", nameof(code));
        if (string.IsNullOrWhiteSpace(actorUserId))
            throw new ArgumentException("Actor user id is required.", nameof(actorUserId));
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length < 10 || reason.Trim().Length > 500)
            throw new ArgumentException("A reason of 10 to 500 characters is required for this SuperAdmin action.", nameof(reason));

        var institution = new Institution(name, code);
        await _repository.CreateWithDefaultsAsync(institution, actorUserId, reason.Trim(), cancellationToken);
        return institution;
    }
}
