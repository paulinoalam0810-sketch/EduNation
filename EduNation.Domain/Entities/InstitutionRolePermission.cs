namespace EduNation.Domain.Entities;

public sealed class InstitutionRolePermission
{
    public Guid InstitutionId { get; private set; }
    public Guid InstitutionRoleId { get; private set; }
    public string PermissionCode { get; private set; } = string.Empty;

    private InstitutionRolePermission() { }

    public InstitutionRolePermission(Guid institutionId, Guid institutionRoleId, string permissionCode)
    {
        if (institutionId == Guid.Empty || institutionRoleId == Guid.Empty) throw new ArgumentException("Institution and role are required.");
        if (string.IsNullOrWhiteSpace(permissionCode)) throw new ArgumentException("Permission is required.", nameof(permissionCode));
        InstitutionId = institutionId;
        InstitutionRoleId = institutionRoleId;
        PermissionCode = permissionCode.Trim();
    }
}
