using EduNation.Application.Abstractions.Persistence;
using EduNation.Domain.Entities;
namespace EduNation.Application.AuditLogs;
public sealed class GetAuditLogsUseCase
{
 private readonly IAuditLogRepository _repository; public GetAuditLogsUseCase(IAuditLogRepository repository)=>_repository=repository;
 public Task<IReadOnlyList<AuditLog>> ExecuteAsync(string? entityType,string? entityId,int take,CancellationToken ct)
 { if(take<1||take>200)throw new ArgumentOutOfRangeException(nameof(take),"Take must be between 1 and 200.");if(string.IsNullOrWhiteSpace(entityType)!=string.IsNullOrWhiteSpace(entityId))throw new ArgumentException("Entity type and entity id must be provided together.");return string.IsNullOrWhiteSpace(entityType)?_repository.GetRecentAsync(take,ct):_repository.GetByEntityAsync(entityType.Trim(),entityId!.Trim(),take,ct); }
}
