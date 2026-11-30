namespace EduNation.Domain.Entities;

public sealed class InstitutionNotification
{
    public Guid Id { get; private set; }
    public Guid InstitutionId { get; private set; }
    public string RecipientUserId { get; private set; } = string.Empty;
    public string Type { get; private set; } = string.Empty;
    public string Title { get; private set; } = string.Empty;
    public string Message { get; private set; } = string.Empty;
    public string? ActionUrl { get; private set; }
    public string DeduplicationKey { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? ReadAt { get; private set; }

    private InstitutionNotification() { }

    public InstitutionNotification(
        Guid institutionId,
        string recipientUserId,
        string type,
        string title,
        string message,
        string? actionUrl,
        string deduplicationKey)
    {
        if (institutionId == Guid.Empty)
            throw new ArgumentException("Institution is required.", nameof(institutionId));
        if (string.IsNullOrWhiteSpace(recipientUserId) || recipientUserId.Length > 450)
            throw new ArgumentException("A valid recipient user is required.", nameof(recipientUserId));
        if (string.IsNullOrWhiteSpace(type) || type.Trim().Length > 50)
            throw new ArgumentException("Notification type is required and cannot exceed 50 characters.", nameof(type));
        if (string.IsNullOrWhiteSpace(title) || title.Trim().Length > 160)
            throw new ArgumentException("Notification title is required and cannot exceed 160 characters.", nameof(title));
        if (string.IsNullOrWhiteSpace(message) || message.Trim().Length > 1000)
            throw new ArgumentException("Notification message is required and cannot exceed 1000 characters.", nameof(message));
        if (string.IsNullOrWhiteSpace(deduplicationKey) || deduplicationKey.Trim().Length > 160)
            throw new ArgumentException("A deduplication key is required and cannot exceed 160 characters.", nameof(deduplicationKey));
        if (actionUrl is not null
            && (!actionUrl.StartsWith('/') || actionUrl.StartsWith("//", StringComparison.Ordinal)
                || actionUrl.Contains('\\') || actionUrl.Any(char.IsControl) || actionUrl.Length > 512))
            throw new ArgumentException("Notification action URL must be a safe relative application path.", nameof(actionUrl));

        Id = Guid.NewGuid();
        InstitutionId = institutionId;
        RecipientUserId = recipientUserId.Trim();
        Type = type.Trim();
        Title = title.Trim();
        Message = message.Trim();
        ActionUrl = actionUrl;
        DeduplicationKey = deduplicationKey.Trim();
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public void MarkRead(DateTimeOffset readAt)
    {
        if (readAt == default) throw new ArgumentException("Read timestamp is required.", nameof(readAt));
        ReadAt ??= readAt;
    }
}
