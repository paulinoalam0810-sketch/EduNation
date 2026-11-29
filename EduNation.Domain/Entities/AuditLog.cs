namespace EduNation.Domain.Entities;
public sealed class AuditLog
{
 public Guid Id { get; private set; }
 public Guid InstitutionId { get; private set; }
 public string ActorUserId { get; private set; } = string.Empty;
 public string EntityType { get; private set; } = string.Empty;
 public string EntityId { get; private set; } = string.Empty;
 public string Action { get; private set; } = string.Empty;
 public string ChangedFields { get; private set; } = "[]";
 public DateTimeOffset OccurredAt { get; private set; }
 private AuditLog() { }
 public AuditLog(Guid institutionId,string actorUserId,string entityType,string entityId,string action,string changedFields)
 { if(string.IsNullOrWhiteSpace(actorUserId)||string.IsNullOrWhiteSpace(entityType)||string.IsNullOrWhiteSpace(entityId)||string.IsNullOrWhiteSpace(action))throw new ArgumentException("Audit identity and action fields are required.");if(institutionId==Guid.Empty)throw new ArgumentException("Institution id is required.",nameof(institutionId));Id=Guid.NewGuid();InstitutionId=institutionId;ActorUserId=actorUserId;EntityType=entityType;EntityId=entityId;Action=action;ChangedFields=changedFields;OccurredAt=DateTimeOffset.UtcNow; }
}
