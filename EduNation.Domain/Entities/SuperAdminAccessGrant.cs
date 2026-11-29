namespace EduNation.Domain.Entities;

public sealed class SuperAdminAccessGrant
{
    public Guid Id { get; private set; }
    public string UserId { get; private set; } = string.Empty;
    public Guid InstitutionId { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset ExpiresAt { get; private set; }
    public DateTimeOffset? RevokedAt { get; private set; }

    private SuperAdminAccessGrant() { }

    public SuperAdminAccessGrant(string userId, Guid institutionId, string reason, DateTimeOffset expiresAt)
    {
        if (string.IsNullOrWhiteSpace(userId)) throw new ArgumentException("User is required.", nameof(userId));
        if (institutionId == Guid.Empty) throw new ArgumentException("Institution is required.", nameof(institutionId));
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length < 10 || reason.Trim().Length > 500)
            throw new ArgumentException("Reason must contain 10 to 500 characters.", nameof(reason));
        if (expiresAt <= DateTimeOffset.UtcNow) throw new ArgumentException("Expiration must be in the future.", nameof(expiresAt));

        Id = Guid.NewGuid();
        UserId = userId;
        InstitutionId = institutionId;
        Reason = reason.Trim();
        CreatedAt = DateTimeOffset.UtcNow;
        ExpiresAt = expiresAt;
    }

    public void Revoke(DateTimeOffset now) => RevokedAt ??= now;
}
