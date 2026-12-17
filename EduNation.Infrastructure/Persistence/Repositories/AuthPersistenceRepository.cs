using EduNation.Application.Abstractions.Persistence;
using EduNation.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EduNation.Infrastructure.Persistence.Repositories;

public sealed class AuthPersistenceRepository : IAuthPersistenceRepository
{
    private readonly ApplicationDbContext _db;

    public AuthPersistenceRepository(ApplicationDbContext db) => _db = db;

    public Task<bool> IsTeacherAccountAsync(
        string userId, Guid institutionId, CancellationToken cancellationToken)
        => _db.UserInstitutions.AnyAsync(membership =>
            membership.UserId == userId
            && membership.InstitutionId == institutionId
            && membership.Status == MembershipStatus.Active
            && membership.AccountType == "Teacher",
            cancellationToken);

    public async Task<bool> HasSensitiveInstitutionPermissionsAsync(
        string userId, Guid institutionId, CancellationToken cancellationToken)
    {
        var hasAssignedSensitivePermission = await (
            from membership in _db.UserInstitutions
            join assignment in _db.UserInstitutionRoles
                on new { membership.UserId, membership.InstitutionId }
                equals new { assignment.UserId, assignment.InstitutionId }
            join role in _db.InstitutionRoles
                on new { assignment.InstitutionId, assignment.InstitutionRoleId }
                equals new { role.InstitutionId, InstitutionRoleId = role.Id }
            join permission in _db.InstitutionRolePermissions
                on new { assignment.InstitutionId, assignment.InstitutionRoleId }
                equals new { permission.InstitutionId, permission.InstitutionRoleId }
            where membership.UserId == userId
                && membership.InstitutionId == institutionId
                && membership.Status == MembershipStatus.Active
                && role.IsActive
                && permission.PermissionCode != "courses.read"
            select permission.PermissionCode).AnyAsync(cancellationToken);

        if (hasAssignedSensitivePermission) return true;

        // Compatibility for legacy memberships that predate UserInstitutionRoles.
        return await _db.UserInstitutions.AnyAsync(membership =>
            membership.UserId == userId
            && membership.InstitutionId == institutionId
            && membership.Status == MembershipStatus.Active
            && !_db.UserInstitutionRoles.Any(assignment =>
                assignment.UserId == userId && assignment.InstitutionId == institutionId)
            && (membership.Role == "Owner" || membership.Role == "Admin" || membership.Role == "Coordinator"),
            cancellationToken);
    }

    public Task<bool> IsInstitutionActiveAsync(Guid institutionId, CancellationToken cancellationToken)
        => _db.Institutions.IgnoreQueryFilters().AnyAsync(
            item => item.Id == institutionId && item.IsActive, cancellationToken);

    public async Task<IReadOnlyList<ActiveInstitutionMembership>> GetActiveMembershipsAsync(
        string userId, CancellationToken cancellationToken)
    {
        var memberships = await (
            from membership in _db.UserInstitutions
            join institution in _db.Institutions.IgnoreQueryFilters()
                on membership.InstitutionId equals institution.Id
            where membership.UserId == userId
                && membership.Status == MembershipStatus.Active
                && institution.IsActive
            select new { membership.InstitutionId, membership.Role, institution.Name, institution.Code }
        ).ToListAsync(cancellationToken);

        if (memberships.Count == 0)
            return [];

        var institutionIds = memberships.Select(item => item.InstitutionId).ToArray();
        var roleAssignments = await (
            from assignment in _db.UserInstitutionRoles.IgnoreQueryFilters()
            join role in _db.InstitutionRoles.IgnoreQueryFilters()
                on assignment.InstitutionRoleId equals role.Id
            where assignment.UserId == userId
                && institutionIds.Contains(assignment.InstitutionId)
                && role.InstitutionId == assignment.InstitutionId
                && role.IsActive
            select new { assignment.InstitutionId, role.Name }
        ).ToListAsync(cancellationToken);

        var rolesByInstitution = roleAssignments.ToLookup(item => item.InstitutionId, item => item.Name);
        return memberships.Select(membership =>
        {
            var roleNames = rolesByInstitution[membership.InstitutionId].ToList();
            if (roleNames.Count == 0)
                roleNames.Add(membership.Role);
            return new ActiveInstitutionMembership(
                membership.InstitutionId, membership.Name, membership.Code, roleNames);
        }).ToList();
    }

    public async Task RevokeSuperAdminGrantsAsync(
        string userId, string reason, CancellationToken cancellationToken)
    {
        var grants = await _db.SuperAdminAccessGrants
            .Where(grant => grant.UserId == userId && grant.RevokedAt == null)
            .ToListAsync(cancellationToken);

        if (grants.Count == 0)
            return;

        foreach (var grant in grants)
        {
            grant.Revoke(DateTimeOffset.UtcNow);
            _db.SuperAdminAuditLogs.Add(new SuperAdminAuditLog(
                userId,
                grant.InstitutionId,
                "SuperAdminAccessGrantRevoked",
                reason,
                targetUserId: userId,
                metadata: $"GrantId={grant.Id}"));
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task AddSuperAdminAccessGrantAsync(
        SuperAdminAccessGrant grant, string reason, CancellationToken cancellationToken)
    {
        _db.SuperAdminAccessGrants.Add(grant);
        _db.SuperAdminAuditLogs.Add(new SuperAdminAuditLog(
            grant.UserId,
            grant.InstitutionId,
            "InstitutionScopeGranted",
            reason,
            metadata: $"GrantId={grant.Id}"));
        await _db.SaveChangesAsync(cancellationToken);
    }
}
