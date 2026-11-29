using EduNation.Domain.Entities;

namespace EduNation.Application.Abstractions.Persistence;

public interface IInstitutionRoleRepository
{
    Task<IReadOnlyList<PermissionDefinition>> GetPermissionCatalogAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<InstitutionRole>> GetActiveRolesAsync(Guid institutionId, CancellationToken cancellationToken);
    Task<bool> RoleNameExistsAsync(Guid institutionId, string normalizedName, CancellationToken cancellationToken);
    Task AddRoleAsync(InstitutionRole role, CancellationToken cancellationToken);
    Task<InstitutionRole?> GetRoleAsync(Guid institutionId, Guid roleId, CancellationToken cancellationToken);
    Task<IReadOnlyList<UserInstitution>> GetLegacyMembershipsAsync(Guid institutionId, string roleName, CancellationToken cancellationToken);
    Task<bool> HasAssignmentsAsync(Guid roleId, CancellationToken cancellationToken);
    Task<bool> RoleExistsAsync(Guid institutionId, Guid roleId, CancellationToken cancellationToken);
    Task<IReadOnlyList<string>> GetRolePermissionCodesAsync(Guid institutionId, Guid roleId, CancellationToken cancellationToken);
    Task<IReadOnlySet<string>> GetValidPermissionCodesAsync(IReadOnlyCollection<string> requestedCodes, CancellationToken cancellationToken);
    Task ReplaceRolePermissionsAsync(Guid institutionId, Guid roleId, IReadOnlyCollection<string> permissionCodes, CancellationToken cancellationToken);
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
