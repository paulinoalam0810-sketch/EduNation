namespace EduNation.Application.Abstractions.Tenancy;

public interface IWritableTenantContext : ITenantContext
{
    void SetInstitutionOverride(Guid? institutionId);
}
