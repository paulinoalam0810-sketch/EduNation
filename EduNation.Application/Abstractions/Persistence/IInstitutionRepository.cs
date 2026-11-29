using EduNation.Domain.Entities;

namespace EduNation.Application.Abstractions.Persistence;

public interface IInstitutionRepository
{
    Task<IReadOnlyList<Institution>> GetActiveAsync(Guid? institutionId, CancellationToken cancellationToken);
    Task<Institution?> GetActiveByIdAsync(Guid institutionId, CancellationToken cancellationToken);
    Task<IReadOnlyList<InstitutionMemberSummary>?> GetUsersAsync(Guid institutionId, CancellationToken cancellationToken);
    Task CreateWithDefaultsAsync(Institution institution, string actorUserId, string reason, CancellationToken cancellationToken);
}
