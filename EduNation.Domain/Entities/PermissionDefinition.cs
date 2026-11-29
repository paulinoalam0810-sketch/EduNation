namespace EduNation.Domain.Entities;

public sealed class PermissionDefinition
{
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string Category { get; private set; } = string.Empty;
    public string? Description { get; private set; }

    private PermissionDefinition() { }

    public PermissionDefinition(string code, string name, string category, string? description = null)
    {
        if (string.IsNullOrWhiteSpace(code) || code.Length > 120) throw new ArgumentException("Invalid permission code.", nameof(code));
        if (string.IsNullOrWhiteSpace(name) || name.Length > 120) throw new ArgumentException("Invalid permission name.", nameof(name));
        if (string.IsNullOrWhiteSpace(category) || category.Length > 80) throw new ArgumentException("Invalid permission category.", nameof(category));
        Code = code.Trim();
        Name = name.Trim();
        Category = category.Trim();
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
    }
}
