namespace EduNation.Application.SuperAdminAudit;

public sealed record SuperAdminAccessGrantItem(
    Guid Id,
    string UserId,
    string UserEmail,
    Guid InstitutionId,
    string Reason,
    DateTimeOffset CreatedAt,
    DateTimeOffset ExpiresAt,
    DateTimeOffset? RevokedAt);
