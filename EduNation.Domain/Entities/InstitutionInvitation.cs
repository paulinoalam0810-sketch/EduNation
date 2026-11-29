namespace EduNation.Domain.Entities;

public sealed class InstitutionInvitation
{
    public Guid Id { get; private set; }
    public Guid InstitutionId { get; private set; }
    public string Email { get; private set; } = string.Empty;
    public string TokenHash { get; private set; } = string.Empty;
    public Guid InstitutionRoleId { get; private set; }
    public string InvitedByUserId { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset ExpiresAt { get; private set; }
    public DateTimeOffset? AcceptedAt { get; private set; }
    public DateTimeOffset? RevokedAt { get; private set; }

    public bool IsUsable(DateTimeOffset now) => AcceptedAt is null && RevokedAt is null && ExpiresAt > now;

    private InstitutionInvitation() { }

    public InstitutionInvitation(Guid institutionId, string email, string tokenHash, Guid roleId, string invitedByUserId, DateTimeOffset expiresAt)
    {
        if (institutionId == Guid.Empty || roleId == Guid.Empty) throw new ArgumentException("Institution and role are required.");
        if (string.IsNullOrWhiteSpace(email) || email.Length > 256) throw new ArgumentException("Invalid email.", nameof(email));
        if (string.IsNullOrWhiteSpace(tokenHash) || tokenHash.Length != 64) throw new ArgumentException("Invalid invitation token hash.", nameof(tokenHash));
        if (string.IsNullOrWhiteSpace(invitedByUserId)) throw new ArgumentException("Inviter is required.", nameof(invitedByUserId));
        if (expiresAt <= DateTimeOffset.UtcNow) throw new ArgumentException("Invitation expiration must be in the future.", nameof(expiresAt));
        Id = Guid.NewGuid();
        InstitutionId = institutionId;
        Email = email.Trim().ToUpperInvariant();
        TokenHash = tokenHash;
        InstitutionRoleId = roleId;
        InvitedByUserId = invitedByUserId;
        CreatedAt = DateTimeOffset.UtcNow;
        ExpiresAt = expiresAt;
    }

    public void Accept(DateTimeOffset now)
    {
        if (!IsUsable(now)) throw new InvalidOperationException("Invitation is expired, revoked, or already accepted.");
        AcceptedAt = now;
    }

    public void Revoke(DateTimeOffset now)
    {
        if (AcceptedAt is not null) throw new InvalidOperationException("Accepted invitations cannot be revoked.");
        RevokedAt = now;
    }
}
