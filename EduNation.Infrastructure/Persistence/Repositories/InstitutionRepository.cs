using EduNation.Application.Abstractions.Persistence;
using EduNation.Application.Abstractions.Tenancy;
using EduNation.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EduNation.Infrastructure.Persistence.Repositories;

public sealed class InstitutionRepository : IInstitutionRepository
{
    private readonly ApplicationDbContext _db;
    private readonly IWritableTenantContext _writableTenantContext;

    public InstitutionRepository(ApplicationDbContext db, IWritableTenantContext writableTenantContext)
    {
        _db = db;
        _writableTenantContext = writableTenantContext;
    }

    public async Task<IReadOnlyList<Institution>> GetActiveAsync(
        Guid? institutionId,
        CancellationToken cancellationToken)
    {
        var query = institutionId.HasValue ? _db.Institutions.AsNoTracking() : _db.Institutions.IgnoreQueryFilters().AsNoTracking();
        if (institutionId.HasValue)
            query = query.Where(item => item.Id == institutionId.Value && item.IsActive);

        return await query.OrderBy(item => item.Name).ToListAsync(cancellationToken);
    }

    public Task<Institution?> GetActiveByIdAsync(Guid institutionId, CancellationToken cancellationToken)
        => _db.Institutions.AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == institutionId && item.IsActive, cancellationToken);

    public async Task<Institution?> UpdateProfileAsync(
        Guid institutionId, string name, string? contactEmail, string? phone,
        string? website, string? address, string? city, string? province, string? country,
        CancellationToken cancellationToken)
    {
        if (_writableTenantContext.InstitutionId != institutionId)
            return null;

        var institution = await _db.Institutions
            .FirstOrDefaultAsync(item => item.Id == institutionId && item.IsActive, cancellationToken);
        if (institution is null) return null;

        institution.UpdateProfile(name, contactEmail, phone, website, address, city, province, country);
        await _db.SaveChangesAsync(cancellationToken);
        return institution;
    }

    public async Task<Institution?> UpdateGlobalAsync(
        Guid institutionId, string name, string actorUserId, string reason, CancellationToken cancellationToken)
    {
        var institution = await _db.Institutions.IgnoreQueryFilters()
            .FirstOrDefaultAsync(item => item.Id == institutionId, cancellationToken);
        if (institution is null || !institution.IsActive) return null;

        institution.UpdateProfile(name, institution.ContactEmail, institution.Phone, institution.Website,
            institution.Address, institution.City, institution.Province, institution.Country);
        _db.SuperAdminAuditLogs.Add(new SuperAdminAuditLog(
            actorUserId, institution.Id, "InstitutionUpdated", reason));
        await _db.SaveChangesAsync(cancellationToken);
        return institution;
    }

    public async Task<bool> DeactivateGlobalAsync(
        Guid institutionId, string actorUserId, string reason, CancellationToken cancellationToken)
    {
        var institution = await _db.Institutions.IgnoreQueryFilters()
            .FirstOrDefaultAsync(item => item.Id == institutionId, cancellationToken);
        if (institution is null) return false;
        if (string.Equals(institution.Code, "DEFAULT", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("The Default Institution cannot be deactivated.");
        if (!institution.IsActive) return true;

        institution.Deactivate();
        _db.SuperAdminAuditLogs.Add(new SuperAdminAuditLog(
            actorUserId, institution.Id, "InstitutionDeactivated", reason));
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }
    public async Task<IReadOnlyList<InstitutionMemberSummary>?> GetUsersAsync(
        Guid institutionId,
        CancellationToken cancellationToken)
    {
        var exists = await _db.Institutions.AsNoTracking()
            .AnyAsync(item => item.Id == institutionId && item.IsActive, cancellationToken);
        if (!exists)
            return null;

        var members = await (
            from membership in _db.UserInstitutions.AsNoTracking()
            join user in _db.Users.AsNoTracking() on membership.UserId equals user.Id
            where membership.InstitutionId == institutionId
            orderby user.Email
            select new
            {
                membership.UserId,
                Email = user.Email ?? string.Empty,
                membership.Role,
                membership.Status,
                membership.CreatedAt
            }).ToListAsync(cancellationToken);

        var userIds = members.Select(item => item.UserId).ToArray();
        var assignedRoles = await (
            from assignment in _db.UserInstitutionRoles.AsNoTracking()
            join role in _db.InstitutionRoles.AsNoTracking()
                on assignment.InstitutionRoleId equals role.Id
            where assignment.InstitutionId == institutionId && userIds.Contains(assignment.UserId)
                && role.IsActive
            select new { assignment.UserId, role.Name })
            .ToListAsync(cancellationToken);

        return members.Select(member => new InstitutionMemberSummary(
            member.UserId,
            member.Email,
            member.Role,
            member.Status.ToString(),
            member.CreatedAt,
            assignedRoles.Where(item => item.UserId == member.UserId)
                .Select(item => item.Name)
                .OrderBy(name => name, StringComparer.Ordinal)
                .ToArray())).ToList();
    }

    public async Task CreateWithDefaultsAsync(
        Institution institution,
        string actorUserId,
        string reason,
        CancellationToken cancellationToken)
    {
        _writableTenantContext.SetInstitutionOverride(institution.Id);
        try
        {
            await _db.Institutions.AddAsync(institution, cancellationToken);

            var permissionCodes = await _db.PermissionDefinitions
                .Select(permission => permission.Code)
                .ToListAsync(cancellationToken);

            var rolePermissions = new Dictionary<string, IReadOnlyCollection<string>>(StringComparer.Ordinal)
            {
                ["Owner"] = permissionCodes,
                ["Admin"] = permissionCodes,
                ["Coordinator"] = permissionCodes.Where(code => code is
                    "students.read" or "teachers.read" or "courses.read" or "enrollments.read"
                    or "attendance.read" or "attendance.manage" or "grades.read" or "academic-periods.read"
                    or "finance.read" or "finance.charges.manage" or "finance.payments.record"
                    or "messages.read" or "messages.send").ToArray(),
                ["Teacher"] = permissionCodes.Where(code => code is
                    "courses.read" or "messages.read" or "messages.send").ToArray(),
                ["Student"] = [],
                ["Guardian"] = []
            };

            foreach (var (roleName, permissions) in rolePermissions)
            {
                var role = new InstitutionRole(institution.Id, roleName, isSystem: true);
                _db.InstitutionRoles.Add(role);
                foreach (var permissionCode in permissions)
                    _db.InstitutionRolePermissions.Add(
                        new InstitutionRolePermission(institution.Id, role.Id, permissionCode));
            }

            _db.SuperAdminAuditLogs.Add(new SuperAdminAuditLog(
                actorUserId, institution.Id, "InstitutionCreated", reason));

            await _db.SaveChangesAsync(cancellationToken);
        }
        finally
        {
            _writableTenantContext.SetInstitutionOverride(null);
        }
    }
}
