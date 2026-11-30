namespace EduNation.Application.Notifications;

public sealed record InstitutionNotificationItem(
    Guid Id,
    string Type,
    string Title,
    string Message,
    string? ActionUrl,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ReadAt)
{
    public bool IsRead => ReadAt.HasValue;
}
