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
        var query = _db.Institutions.AsNoTracking().Where(item => item.IsActive);
        if (institutionId.HasValue)
            query = query.Where(item => item.Id == institutionId.Value);

        return await query.OrderBy(item => item.Name).ToListAsync(cancellationToken);
    }

    public Task<Institution?> GetActiveByIdAsync(Guid institutionId, CancellationToken cancellationToken)
        => _db.Institutions.AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == institutionId && item.IsActive, cancellationToken);

    public async Task<IReadOnlyList<UserInstitution>?> GetUsersAsync(
        Guid institutionId,
        CancellationToken cancellationToken)
    {
        var exists = await _db.Institutions.AsNoTracking()
            .AnyAsync(item => item.Id == institutionId && item.IsActive, cancellationToken);
        if (!exists)
            return null;

        return await _db.UserInstitutions.AsNoTracking()
            .Where(item => item.InstitutionId == institutionId)
            .ToListAsync(cancellationToken);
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
                    or "attendance.read" or "attendance.manage" or "grades.read" or "academic-periods.read").ToArray(),
                ["Teacher"] = ["courses.read"],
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
