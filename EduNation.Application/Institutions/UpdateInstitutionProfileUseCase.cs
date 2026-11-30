using EduNation.Application.Abstractions.Persistence;
using EduNation.Domain.Entities;

namespace EduNation.Application.Institutions;

public sealed class UpdateInstitutionProfileUseCase
{
    private readonly IInstitutionRepository _repository;

    public UpdateInstitutionProfileUseCase(IInstitutionRepository repository) => _repository = repository;

    public Task<Institution?> ExecuteAsync(
        Guid institutionId,
        string name,
        string? contactEmail,
        string? phone,
        string? website,
        string? address,
        string? city,
        string? province,
        string? country,
        CancellationToken cancellationToken)
    {
        if (institutionId == Guid.Empty)
            throw new ArgumentException("Institution id is required.", nameof(institutionId));

        return _repository.UpdateProfileAsync(
            institutionId, name, contactEmail, phone, website, address, city, province, country, cancellationToken);
    }
}
