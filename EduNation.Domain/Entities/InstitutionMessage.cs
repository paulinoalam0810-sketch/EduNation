namespace EduNation.Domain.Entities;

public sealed class InstitutionMessage
{
    public Guid Id { get; private set; }
    public Guid ConversationId { get; private set; }
    public Guid InstitutionId { get; private set; }
    public string SenderUserId { get; private set; } = string.Empty;
    public string Body { get; private set; } = string.Empty;
    public DateTimeOffset SentAt { get; private set; }

    private InstitutionMessage() { }

    public InstitutionMessage(Guid conversationId, Guid institutionId, string senderUserId, string body, DateTimeOffset sentAt)
    {
        if (conversationId == Guid.Empty || institutionId == Guid.Empty) throw new ArgumentException("Conversation and institution are required.");
        if (string.IsNullOrWhiteSpace(senderUserId) || senderUserId.Length > 450) throw new ArgumentException("Sender is required.", nameof(senderUserId));
        if (string.IsNullOrWhiteSpace(body) || body.Trim().Length > 5000) throw new ArgumentException("Message is required and cannot exceed 5000 characters.", nameof(body));
        if (sentAt == default) throw new ArgumentException("Send time is required.", nameof(sentAt));
        Id = Guid.NewGuid();
        ConversationId = conversationId;
        InstitutionId = institutionId;
        SenderUserId = senderUserId.Trim();
        Body = body.Trim();
        SentAt = sentAt;
    }
}
