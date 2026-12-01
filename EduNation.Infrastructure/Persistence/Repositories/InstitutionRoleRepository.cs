using EduNation.Application.Abstractions.Persistence;
using EduNation.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EduNation.Infrastructure.Persistence.Repositories;

public sealed class InstitutionRoleRepository : IInstitutionRoleRepository
{
    private readonly ApplicationDbContext _db;

    public InstitutionRoleRepository(ApplicationDbContext db) => _db = db;

    public async Task<IReadOnlyList<PermissionDefinition>> GetPermissionCatalogAsync(CancellationToken cancellationToken)
        => await _db.PermissionDefinitions.AsNoTracking()
            .OrderBy(permission => permission.Category)
            .ThenBy(permission => permission.Name)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<InstitutionRole>> GetActiveRolesAsync(Guid institutionId, CancellationToken cancellationToken)
        => await _db.InstitutionRoles.AsNoTracking()
            .Where(role => role.InstitutionId == institutionId && role.IsActive)
            .OrderBy(role => role.Name)
            .ToListAsync(cancellationToken);

    public Task<bool> RoleNameExistsAsync(Guid institutionId, string normalizedName, CancellationToken cancellationToken)
        => _db.InstitutionRoles.AnyAsync(
            role => role.InstitutionId == institutionId && role.NormalizedName == normalizedName,
            cancellationToken);

    public async Task AddRoleAsync(InstitutionRole role, CancellationToken cancellationToken)
    {
        await _db.InstitutionRoles.AddAsync(role, cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public Task<InstitutionRole?> GetRoleAsync(Guid institutionId, Guid roleId, CancellationToken cancellationToken)
        => _db.InstitutionRoles.SingleOrDefaultAsync(
            role => role.Id == roleId && role.InstitutionId == institutionId,
            cancellationToken);

    public async Task<IReadOnlyList<UserInstitution>> GetLegacyMembershipsAsync(
        Guid institutionId, string roleName, CancellationToken cancellationToken)
        => await _db.UserInstitutions
            .Where(item => item.InstitutionId == institutionId && item.Role == roleName)
            .ToListAsync(cancellationToken);

    public Task<bool> HasAssignmentsAsync(Guid roleId, CancellationToken cancellationToken)
        => _db.UserInstitutionRoles.AnyAsync(item => item.InstitutionRoleId == roleId, cancellationToken);

    public Task<bool> RoleExistsAsync(Guid institutionId, Guid roleId, CancellationToken cancellationToken)
        => _db.InstitutionRoles.AnyAsync(
            role => role.Id == roleId && role.InstitutionId == institutionId,
            cancellationToken);

    public async Task<IReadOnlyList<string>> GetRolePermissionCodesAsync(
        Guid institutionId, Guid roleId, CancellationToken cancellationToken)
        => await _db.InstitutionRolePermissions.AsNoTracking()
            .Where(item => item.InstitutionId == institutionId && item.InstitutionRoleId == roleId)
            .Select(item => item.PermissionCode)
            .OrderBy(code => code)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlySet<string>> GetValidPermissionCodesAsync(
        IReadOnlyCollection<string> requestedCodes, CancellationToken cancellationToken)
        => (await _db.PermissionDefinitions
            .Where(permission => requestedCodes.Contains(permission.Code))
            .Select(permission => permission.Code)
            .ToListAsync(cancellationToken))
            .ToHashSet(StringComparer.Ordinal);

    public async Task ReplaceRolePermissionsAsync(
        Guid institutionId, Guid roleId, IReadOnlyCollection<string> permissionCodes, CancellationToken cancellationToken)
    {
        var affectedUserIds = await _db.UserInstitutionRoles
            .Where(item => item.InstitutionId == institutionId && item.InstitutionRoleId == roleId)
            .Select(item => item.UserId)
            .Distinct()
            .ToListAsync(cancellationToken);

        var existing = await _db.InstitutionRolePermissions
            .Where(item => item.InstitutionId == institutionId && item.InstitutionRoleId == roleId)
            .ToListAsync(cancellationToken);
        _db.InstitutionRolePermissions.RemoveRange(existing);

        foreach (var code in permissionCodes)
            _db.InstitutionRolePermissions.Add(new InstitutionRolePermission(institutionId, roleId, code));

        // Permission changes can newly expose sensitive operations. Revoke existing access and refresh
        // sessions so every affected member must authenticate again under the current MFA policy.
        if (affectedUserIds.Count > 0)
        {
            var users = await _db.Users
                .Where(user => affectedUserIds.Contains(user.Id))
                .ToListAsync(cancellationToken);
            foreach (var user in users)
                user.SecurityStamp = Guid.NewGuid().ToString();

            var now = DateTimeOffset.UtcNow;
            var refreshTokens = await _db.RefreshTokens
                .Where(token => affectedUserIds.Contains(token.UserId) && token.RevokedAt == null)
                .ToListAsync(cancellationToken);
            foreach (var token in refreshTokens)
                token.Revoke(now);
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
        => _db.SaveChangesAsync(cancellationToken);
}
