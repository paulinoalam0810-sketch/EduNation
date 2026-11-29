namespace EduNation.Domain.Entities;

public sealed class SubjectCatalogItem
{
    public Guid Id { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public bool IsActive { get; private set; }
    private SubjectCatalogItem() { }
    public SubjectCatalogItem(string code,string name,string? description=null)
    { if(string.IsNullOrWhiteSpace(code)||string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Subject code and name are required."); Id=Guid.NewGuid(); Code=code.Trim().ToUpperInvariant(); Name=name.Trim(); Description=description?.Trim(); IsActive=true; }
}

public sealed class InstitutionSubject
{
    public Guid Id { get; private set; }
    public Guid InstitutionId { get; private set; }
    public Guid SubjectCatalogItemId { get; private set; }
    public string DisplayName { get; private set; } = string.Empty;
    public bool IsEnabled { get; private set; }
    private InstitutionSubject() { }
    public InstitutionSubject(Guid catalogId,string displayName)
    { if(catalogId==Guid.Empty||string.IsNullOrWhiteSpace(displayName)) throw new ArgumentException("Catalog subject and display name are required."); Id=Guid.NewGuid(); SubjectCatalogItemId=catalogId; DisplayName=displayName.Trim(); IsEnabled=true; }
    public void Rename(string name) { if(string.IsNullOrWhiteSpace(name)||name.Trim().Length>150) throw new ArgumentException("Display name is required and cannot exceed 150 characters."); DisplayName=name.Trim(); }
    public void SetEnabled(bool enabled)=>IsEnabled=enabled;
}

public enum SubjectCatalogRequestStatus { Pending, Approved, Rejected }
public sealed class SubjectCatalogRequest
{
    public Guid Id { get; private set; }
    public Guid InstitutionId { get; private set; }
    public string ProposedName { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public string? ReviewNotes { get; private set; }
    public SubjectCatalogRequestStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? ReviewedAt { get; private set; }
    private SubjectCatalogRequest() { }
    public SubjectCatalogRequest(string name,string? description)
    { if(string.IsNullOrWhiteSpace(name)||name.Trim().Length>150) throw new ArgumentException("Proposed subject name is required."); Id=Guid.NewGuid(); ProposedName=name.Trim(); Description=description?.Trim(); Status=SubjectCatalogRequestStatus.Pending; CreatedAt=DateTimeOffset.UtcNow; }
    public void Review(bool approve,string? notes) { if(Status!=SubjectCatalogRequestStatus.Pending) throw new InvalidOperationException("Only pending requests can be reviewed."); Status=approve?SubjectCatalogRequestStatus.Approved:SubjectCatalogRequestStatus.Rejected; ReviewNotes=notes?.Trim(); ReviewedAt=DateTimeOffset.UtcNow; }
}
