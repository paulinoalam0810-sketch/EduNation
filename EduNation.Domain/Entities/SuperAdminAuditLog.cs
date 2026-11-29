namespace EduNation.Domain.Entities;

public sealed class SuperAdminAuditLog
{
    public Guid Id { get; private set; }
    public string ActorUserId { get; private set; } = string.Empty;
    public Guid? InstitutionId { get; private set; }
    public string Action { get; private set; } = string.Empty;
    public string Reason { get; private set; } = string.Empty;
    public string? TargetUserId { get; private set; }
    public string? Metadata { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    private SuperAdminAuditLog() { }

    public SuperAdminAuditLog(string actorUserId, Guid? institutionId, string action, string reason,
        string? targetUserId = null, string? metadata = null)
    {
        if (string.IsNullOrWhiteSpace(actorUserId)) throw new ArgumentException("Actor is required.", nameof(actorUserId));
        if (string.IsNullOrWhiteSpace(action) || action.Length > 100) throw new ArgumentException("Invalid action.", nameof(action));
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length < 10 || reason.Trim().Length > 500)
            throw new ArgumentException("Reason must contain 10 to 500 characters.", nameof(reason));
        if (targetUserId?.Length > 450 || metadata?.Length > 4000) throw new ArgumentException("Audit metadata is too long.");

        Id = Guid.NewGuid();
        ActorUserId = actorUserId;
        InstitutionId = institutionId;
        Action = action.Trim();
        Reason = reason.Trim();
        TargetUserId = targetUserId;
        Metadata = metadata;
        CreatedAt = DateTimeOffset.UtcNow;
    }
}
