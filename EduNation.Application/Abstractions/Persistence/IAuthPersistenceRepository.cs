using EduNation.Domain.Entities;

namespace EduNation.Application.Abstractions.Persistence;

public interface IAuthPersistenceRepository
{
    Task<bool> HasActiveInstitutionAdministratorMembershipAsync(string userId, CancellationToken cancellationToken);
    Task<bool> IsInstitutionActiveAsync(Guid institutionId, CancellationToken cancellationToken);
    Task<IReadOnlyList<ActiveInstitutionMembership>> GetActiveMembershipsAsync(string userId, CancellationToken cancellationToken);
    Task RevokeSuperAdminGrantsAsync(string userId, string reason, CancellationToken cancellationToken);
    Task AddSuperAdminAccessGrantAsync(SuperAdminAccessGrant grant, string reason, CancellationToken cancellationToken);
}
