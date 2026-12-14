namespace EduNation.Domain.Entities;

public sealed class InstitutionConversation
{
    public Guid Id { get; private set; }
    public Guid InstitutionId { get; private set; }
    public string Subject { get; private set; } = string.Empty;
    public string CreatedByUserId { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset LastMessageAt { get; private set; }

    private InstitutionConversation() { }

    public InstitutionConversation(Guid institutionId, string subject, string createdByUserId, DateTimeOffset now)
    {
        if (institutionId == Guid.Empty) throw new ArgumentException("Institution is required.", nameof(institutionId));
        if (string.IsNullOrWhiteSpace(subject) || subject.Trim().Length > 160) throw new ArgumentException("Subject is required and cannot exceed 160 characters.", nameof(subject));
        if (string.IsNullOrWhiteSpace(createdByUserId) || createdByUserId.Length > 450) throw new ArgumentException("Creator is required.", nameof(createdByUserId));
        if (now == default) throw new ArgumentException("Creation time is required.", nameof(now));
        Id = Guid.NewGuid();
        InstitutionId = institutionId;
        Subject = subject.Trim();
        CreatedByUserId = createdByUserId.Trim();
        CreatedAt = now;
        LastMessageAt = now;
    }

    public void Touch(DateTimeOffset now)
    {
        if (now == default) throw new ArgumentException("Timestamp is required.", nameof(now));
        LastMessageAt = now;
    }
}
