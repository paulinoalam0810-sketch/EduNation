namespace EduNation.Domain.Entities;

public sealed class InstitutionRole
{
    public Guid Id { get; private set; }
    public Guid InstitutionId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string NormalizedName { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public bool IsSystem { get; private set; }
    public bool IsActive { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    private InstitutionRole() { }

    public InstitutionRole(Guid institutionId, string name, string? description = null, bool isSystem = false)
    {
        if (institutionId == Guid.Empty) throw new ArgumentException("Institution is required.", nameof(institutionId));
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 80) throw new ArgumentException("Role name must contain 1 to 80 characters.", nameof(name));
        Id = Guid.NewGuid();
        InstitutionId = institutionId;
        Name = name.Trim();
        NormalizedName = Name.ToUpperInvariant();
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        IsSystem = isSystem;
        IsActive = true;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public void Rename(string name, string? description)
    {
        if (IsSystem) throw new InvalidOperationException("System roles cannot be renamed.");
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 80) throw new ArgumentException("Invalid role name.", nameof(name));
        Name = name.Trim();
        NormalizedName = Name.ToUpperInvariant();
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
    }

    public void Deactivate()
    {
        if (IsSystem) throw new InvalidOperationException("System roles cannot be deactivated.");
        IsActive = false;
    }
}
