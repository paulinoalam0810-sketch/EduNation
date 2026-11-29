using Microsoft.EntityFrameworkCore;
using EduNation.Application.Abstractions.Persistence;
using EduNation.Domain.Entities;
namespace EduNation.Infrastructure.Persistence.Repositories;
public sealed class AuditLogRepository : IAuditLogRepository
{
 private readonly ApplicationDbContext _db; public AuditLogRepository(ApplicationDbContext db)=>_db=db;
 public async Task<IReadOnlyList<AuditLog>> GetRecentAsync(int take,CancellationToken ct)=>await _db.AuditLogs.AsNoTracking().OrderByDescending(x=>x.OccurredAt).Take(take).ToListAsync(ct);
 public async Task<IReadOnlyList<AuditLog>> GetByEntityAsync(string entityType,string entityId,int take,CancellationToken ct)=>await _db.AuditLogs.AsNoTracking().Where(x=>x.EntityType==entityType&&x.EntityId==entityId).OrderByDescending(x=>x.OccurredAt).Take(take).ToListAsync(ct);
}
