namespace EduNation.Infrastructure.Persistence.Entities;

public sealed class EmailOutboxMessage
{
    public Guid Id { get; private set; }
    public Guid InstitutionId { get; private set; }
    public Guid RelatedEntityId { get; private set; }
    public string Recipient { get; private set; } = string.Empty;
    public string ProtectedPayload { get; private set; } = string.Empty;
    public DateTime CreatedAt { get; private set; }
    public DateTime NextAttemptAt { get; private set; }
    public DateTime NotAfter { get; private set; }
    public DateTime? SentAt { get; private set; }
    public DateTime? DeadLetteredAt { get; private set; }
    public Guid? LeaseId { get; private set; }
    public DateTime? LeaseExpiresAt { get; private set; }
    public int Attempts { get; private set; }
    public string? LastError { get; private set; }

    private EmailOutboxMessage() { }

    public EmailOutboxMessage(Guid institutionId, Guid relatedEntityId, string recipient, string protectedPayload, DateTime now, DateTime notAfter)
    {
        if (institutionId == Guid.Empty || relatedEntityId == Guid.Empty) throw new ArgumentException("Institution and related entity are required.");
        if (string.IsNullOrWhiteSpace(recipient) || recipient.Length > 256)
            throw new ArgumentException("A valid recipient is required.", nameof(recipient));
        if (string.IsNullOrWhiteSpace(protectedPayload) || protectedPayload.Length > 20000)
            throw new ArgumentException("A protected email payload is required.", nameof(protectedPayload));

        Id = Guid.NewGuid();
        InstitutionId = institutionId;
        RelatedEntityId = relatedEntityId;
        Recipient = recipient.Trim();
        ProtectedPayload = protectedPayload;
        CreatedAt = now;
        NextAttemptAt = now;
        if (notAfter <= now) throw new ArgumentException("Email must expire in the future.", nameof(notAfter));
        NotAfter = notAfter;
    }
}