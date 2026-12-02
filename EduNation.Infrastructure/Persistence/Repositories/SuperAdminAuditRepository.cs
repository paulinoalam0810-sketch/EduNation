using EduNation.Application.Abstractions.Persistence;
using EduNation.Application.SuperAdminAudit;
using EduNation.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EduNation.Infrastructure.Persistence.Repositories;

public sealed class SuperAdminAuditRepository : ISuperAdminAuditRepository
{
    private readonly ApplicationDbContext _db;

    public SuperAdminAuditRepository(ApplicationDbContext db) => _db = db;

    public async Task<SuperAdminAuditPage> GetPageAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var query = _db.SuperAdminAuditLogs.AsNoTracking();
        var total = await query.CountAsync(cancellationToken);
        var projected = query.Select(item => new SuperAdminAuditLogItem(
            item.Id,
            item.ActorUserId,
            item.InstitutionId,
            item.Action,
            item.Reason,
            item.TargetUserId,
            item.Metadata,
            item.CreatedAt));

        List<SuperAdminAuditLogItem> items;
        if (_db.Database.ProviderName?.Contains("Sqlite", StringComparison.OrdinalIgnoreCase) == true)
        {
            // SQLite cannot order DateTimeOffset values in SQL; keep this fallback limited to the test provider.
            var allItems = await projected.ToListAsync(cancellationToken);
            items = allItems
                .OrderByDescending(item => item.CreatedAt)
                .ThenByDescending(item => item.Id)
                .Skip((int)Math.Min(((long)page - 1) * pageSize, int.MaxValue))
                .Take(pageSize)
                .ToList();
        }
        else
        {
            items = await query
                .OrderByDescending(item => item.CreatedAt)
                .ThenByDescending(item => item.Id)
                .Skip((int)Math.Min(((long)page - 1) * pageSize, int.MaxValue))
                .Take(pageSize)
                .Select(item => new SuperAdminAuditLogItem(
                    item.Id,
                    item.ActorUserId,
                    item.InstitutionId,
                    item.Action,
                    item.Reason,
                    item.TargetUserId,
                    item.Metadata,
                    item.CreatedAt))
                .ToListAsync(cancellationToken);
        }

        return new SuperAdminAuditPage(page, pageSize, total, items);
    }

    public async Task<bool> RevokeAccessGrantAsync(
        Guid grantId,
        string actorUserId,
        string reason,
        CancellationToken cancellationToken)
    {
        var grant = await _db.SuperAdminAccessGrants.SingleOrDefaultAsync(
            item => item.Id == grantId, cancellationToken);
        if (grant is null)
            return false;

        grant.Revoke(DateTimeOffset.UtcNow);
        _db.SuperAdminAuditLogs.Add(new SuperAdminAuditLog(
            actorUserId,
            grant.InstitutionId,
            "SuperAdminAccessGrantRevoked",
            reason,
            targetUserId: grant.UserId,
            metadata: $"GrantId={grant.Id}"));

        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
