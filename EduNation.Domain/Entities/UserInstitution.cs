namespace EduNation.Domain.Entities;

public class UserInstitution
{
    public string UserId { get; private set; } = string.Empty;
    public Guid InstitutionId { get; private set; }
    // Legacy single-role field retained during the role migration.
    public string Role { get; private set; } = "Student";
    public Guid? PreviousRoleId { get; private set; }
    public string AccountType { get; private set; } = "Student";
    public MembershipStatus Status { get; private set; } = MembershipStatus.Active;
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? SuspendedAt { get; private set; }
    public DateTimeOffset? RevokedAt { get; private set; }

    public UserInstitution(string userId, Guid institutionId, string role = "Student")
    {
        if (string.IsNullOrWhiteSpace(userId)) throw new ArgumentException("User id cannot be empty.", nameof(userId));
        if (institutionId == Guid.Empty) throw new ArgumentException("Institution id cannot be empty.", nameof(institutionId));
        if (string.IsNullOrWhiteSpace(role)) throw new ArgumentException("Role cannot be empty.", nameof(role));
        UserId = userId;
        InstitutionId = institutionId;
        Role = role.Trim();
        AccountType = role.Trim().ToUpperInvariant() switch
        {
            "STUDENT" => "Student",
            "TEACHER" => "Teacher",
            "TUTOR" => "Tutor",
            "GUARDIAN" or "PARENT" => "Tutor",
            _ => "Staff"
        };
        Status = MembershipStatus.Active;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    private UserInstitution() { }

    public void Suspend(DateTimeOffset now)
    {
        if (Status != MembershipStatus.Active) throw new InvalidOperationException("Only active memberships can be suspended.");
        Status = MembershipStatus.Suspended;
        SuspendedAt = now;
    }

    public void Reactivate()
    {
        if (Status != MembershipStatus.Suspended) throw new InvalidOperationException("Only suspended memberships can be reactivated.");
        Status = MembershipStatus.Active;
        SuspendedAt = null;
    }

    public void Revoke(DateTimeOffset now)
    {
        if (Status == MembershipStatus.Revoked) return;
        Status = MembershipStatus.Revoked;
        RevokedAt = now;
    }

    public void ChangeLegacyRole(string role)
    {
        if (string.IsNullOrWhiteSpace(role)) throw new ArgumentException("Role cannot be empty.", nameof(role));
        Role = role.Trim();
    }

    public void SetPreviousRoleId(Guid? roleId)
    {
        PreviousRoleId = roleId;
    }
}
