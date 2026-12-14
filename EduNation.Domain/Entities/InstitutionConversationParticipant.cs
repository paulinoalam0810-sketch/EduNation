namespace EduNation.Domain.Entities;

public sealed class InstitutionConversationParticipant
{
    public Guid ConversationId { get; private set; }
    public Guid InstitutionId { get; private set; }
    public string UserId { get; private set; } = string.Empty;
    public DateTimeOffset JoinedAt { get; private set; }
    public DateTimeOffset? LastReadAt { get; private set; }

    private InstitutionConversationParticipant() { }

    public InstitutionConversationParticipant(Guid conversationId, Guid institutionId, string userId, DateTimeOffset joinedAt, DateTimeOffset? lastReadAt = null)
    {
        if (conversationId == Guid.Empty || institutionId == Guid.Empty) throw new ArgumentException("Conversation and institution are required.");
        if (string.IsNullOrWhiteSpace(userId) || userId.Length > 450) throw new ArgumentException("Participant is required.", nameof(userId));
        if (joinedAt == default) throw new ArgumentException("Join time is required.", nameof(joinedAt));
        ConversationId = conversationId;
        InstitutionId = institutionId;
        UserId = userId.Trim();
        JoinedAt = joinedAt;
        LastReadAt = lastReadAt;
    }

    public void MarkRead(DateTimeOffset now)
    {
        if (now == default) throw new ArgumentException("Read time is required.", nameof(now));
        if (LastReadAt is null || now > LastReadAt) LastReadAt = now;
    }
}
