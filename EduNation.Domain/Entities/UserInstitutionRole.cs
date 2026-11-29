namespace EduNation.Domain.Entities;

public sealed class UserInstitutionRole
{
    public string UserId { get; private set; } = string.Empty;
    public Guid InstitutionId { get; private set; }
    public Guid InstitutionRoleId { get; private set; }

    private UserInstitutionRole() { }

    public UserInstitutionRole(string userId, Guid institutionId, Guid institutionRoleId)
    {
        if (string.IsNullOrWhiteSpace(userId)) throw new ArgumentException("User is required.", nameof(userId));
        if (institutionId == Guid.Empty || institutionRoleId == Guid.Empty) throw new ArgumentException("Institution and role are required.");
        UserId = userId;
        InstitutionId = institutionId;
        InstitutionRoleId = institutionRoleId;
    }
}
