namespace EduNation.Domain.Entities;

public sealed class RefreshToken
{
    public Guid Id { get; private set; }
    public string UserId { get; private set; } = string.Empty;
    public Guid? InstitutionId { get; private set; }
    public string TokenHash { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset ExpiresAt { get; private set; }
    public DateTimeOffset? RevokedAt { get; private set; }
    public string? ReplacedByTokenHash { get; private set; }
    public string? CreatedByIp { get; private set; }
    public bool IsActive(DateTimeOffset now) => RevokedAt is null && ExpiresAt > now;

    private RefreshToken() { }

    public RefreshToken(string userId, string tokenHash, DateTimeOffset expiresAt, string? createdByIp, Guid? institutionId = null)
    {
        if (string.IsNullOrWhiteSpace(userId)) throw new ArgumentException("User is required.", nameof(userId));
        if (string.IsNullOrWhiteSpace(tokenHash) || tokenHash.Length != 64) throw new ArgumentException("Invalid token hash.", nameof(tokenHash));
        if (expiresAt <= DateTimeOffset.UtcNow) throw new ArgumentException("Expiration must be in the future.", nameof(expiresAt));
        Id = Guid.NewGuid();
        UserId = userId;
        InstitutionId = institutionId;
        TokenHash = tokenHash;
        CreatedAt = DateTimeOffset.UtcNow;
        ExpiresAt = expiresAt;
        CreatedByIp = string.IsNullOrWhiteSpace(createdByIp) ? null : createdByIp[..Math.Min(createdByIp.Length, 64)];
    }

    public void Revoke(DateTimeOffset now, string? replacedByTokenHash = null)
    {
        if (RevokedAt is not null) return;
        RevokedAt = now;
        ReplacedByTokenHash = replacedByTokenHash;
    }
}
