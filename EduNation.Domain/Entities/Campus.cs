namespace EduNation.Domain.Entities;

public sealed class Campus
{
    public Guid Id { get; private set; }
    public Guid InstitutionId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string? Address { get; private set; }
    public bool IsMain { get; private set; }
    public bool IsActive { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    private Campus() { }
    public Campus(string code, string name, string? address = null, bool isMain = false)
    { Code = Required(code, 32, nameof(code)).ToUpperInvariant(); Name = Required(name, 150, nameof(name)); Address = Optional(address, 500); IsMain = isMain; IsActive = true; Id = Guid.NewGuid(); CreatedAt = DateTimeOffset.UtcNow; }
    public void Update(string code, string name, string? address, bool isMain)
    { Code = Required(code, 32, nameof(code)).ToUpperInvariant(); Name = Required(name, 150, nameof(name)); Address = Optional(address, 500); IsMain = isMain; }
    public void SetMain(bool isMain) => IsMain = isMain;
    public void Deactivate() { IsActive = false; IsMain = false; }
    private static string Required(string v,int max,string p) { if(string.IsNullOrWhiteSpace(v)||v.Trim().Length>max) throw new ArgumentException($"{p} is required and cannot exceed {max} characters.",p); return v.Trim(); }
    private static string? Optional(string? v,int max) { var x=v?.Trim(); if(x?.Length>max) throw new ArgumentException($"Value cannot exceed {max} characters."); return string.IsNullOrEmpty(x)?null:x; }
}
