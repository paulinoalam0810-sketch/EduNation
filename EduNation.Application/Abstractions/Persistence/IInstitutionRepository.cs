using EduNation.Domain.Entities;

namespace EduNation.Application.Abstractions.Persistence;

public interface IInstitutionRepository
{
    Task<IReadOnlyList<Institution>> GetActiveAsync(Guid? institutionId, CancellationToken cancellationToken);
    Task<Institution?> GetActiveByIdAsync(Guid institutionId, CancellationToken cancellationToken);
    Task<Institution?> UpdateProfileAsync(Guid institutionId, string name, string? contactEmail, string? phone,
        string? website, string? address, string? city, string? province, string? country, CancellationToken cancellationToken);
    Task<Institution?> UpdateGlobalAsync(Guid institutionId, string name, string actorUserId, string reason, CancellationToken cancellationToken);
    Task<bool> DeactivateGlobalAsync(Guid institutionId, string actorUserId, string reason, CancellationToken cancellationToken);
    Task<IReadOnlyList<InstitutionMemberSummary>?> GetUsersAsync(Guid institutionId, CancellationToken cancellationToken);
    Task CreateWithDefaultsAsync(Institution institution, string actorUserId, string reason, CancellationToken cancellationToken);
}
