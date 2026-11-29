namespace EduNation.Application.SuperAdminAudit;

public sealed record SuperAdminAuditLogItem(
    Guid Id,
    string ActorUserId,
    Guid? InstitutionId,
    string Action,
    string Reason,
    string? TargetUserId,
    string? Metadata,
    DateTimeOffset CreatedAt);

public sealed record SuperAdminAuditPage(
    int Page,
    int PageSize,
    int Total,
    IReadOnlyList<SuperAdminAuditLogItem> Items);
