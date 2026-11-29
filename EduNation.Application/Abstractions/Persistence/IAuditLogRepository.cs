using EduNation.Domain.Entities;
namespace EduNation.Application.Abstractions.Persistence;
public interface IAuditLogRepository
{
 Task<IReadOnlyList<AuditLog>> GetRecentAsync(int take,CancellationToken ct);
 Task<IReadOnlyList<AuditLog>> GetByEntityAsync(string entityType,string entityId,int take,CancellationToken ct);
}
