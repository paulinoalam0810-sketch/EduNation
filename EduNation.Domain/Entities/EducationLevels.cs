namespace EduNation.Domain.Entities;

public sealed class EducationLevelDefinition
{
    public Guid Id { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string DefaultName { get; private set; } = string.Empty;
    public int SortOrder { get; private set; }
    public bool IsStandard { get; private set; }
    private EducationLevelDefinition() { }
    public EducationLevelDefinition(string code,string defaultName,int sortOrder,bool isStandard=true)
    { if(string.IsNullOrWhiteSpace(code)||string.IsNullOrWhiteSpace(defaultName)||sortOrder<1) throw new ArgumentException("Invalid education level definition."); Id=Guid.NewGuid(); Code=code.Trim().ToUpperInvariant(); DefaultName=defaultName.Trim(); SortOrder=sortOrder; IsStandard=isStandard; }
}

public sealed class InstitutionEducationLevel
{
    public Guid Id { get; private set; }
    public Guid InstitutionId { get; private set; }
    public Guid? StandardLevelId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string DisplayName { get; private set; } = string.Empty;
    public int SortOrder { get; private set; }
    public bool IsEnabled { get; private set; }
    public bool IsCustom { get; private set; }
    private InstitutionEducationLevel() { }
    public InstitutionEducationLevel(Guid? standardLevelId,string code,string displayName,int sortOrder,bool isCustom=false)
    { if(string.IsNullOrWhiteSpace(code)||string.IsNullOrWhiteSpace(displayName)||sortOrder<1) throw new ArgumentException("Invalid institutional education level."); if(isCustom==standardLevelId.HasValue) throw new ArgumentException("Custom levels cannot reference a standard level and standard levels must reference one."); Id=Guid.NewGuid(); StandardLevelId=standardLevelId; Code=code.Trim().ToUpperInvariant(); DisplayName=displayName.Trim(); SortOrder=sortOrder; IsEnabled=true; IsCustom=isCustom; }
    public void Rename(string name) { if(string.IsNullOrWhiteSpace(name)||name.Trim().Length>120) throw new ArgumentException("Display name is required and cannot exceed 120 characters."); DisplayName=name.Trim(); }
    public void SetEnabled(bool enabled) => IsEnabled=enabled;
}

public sealed class EducationGrade
{
    public Guid Id { get; private set; }
    public Guid InstitutionId { get; private set; }
    public Guid InstitutionEducationLevelId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public int SortOrder { get; private set; }
    public bool IsActive { get; private set; }
    private EducationGrade() { }
    public EducationGrade(Guid levelId,string code,string name,int sortOrder)
    { if(levelId==Guid.Empty||string.IsNullOrWhiteSpace(code)||string.IsNullOrWhiteSpace(name)||sortOrder<1) throw new ArgumentException("Invalid education grade."); Id=Guid.NewGuid(); InstitutionEducationLevelId=levelId; Code=code.Trim().ToUpperInvariant(); Name=name.Trim(); SortOrder=sortOrder; IsActive=true; }
    public void Update(string code,string name,int sortOrder) { if(string.IsNullOrWhiteSpace(code)||string.IsNullOrWhiteSpace(name)||sortOrder<1) throw new ArgumentException("Invalid education grade."); Code=code.Trim().ToUpperInvariant(); Name=name.Trim(); SortOrder=sortOrder; }
    public void Deactivate()=>IsActive=false;
}
