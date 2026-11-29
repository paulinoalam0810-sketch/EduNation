namespace EduNation.Application.Abstractions.Tenancy
{
    public interface ITenantContext
    {
        Guid? InstitutionId { get; }
        string? UserId { get; }
        bool IsSuperAdmin { get; }
        IReadOnlyCollection<Guid> AllowedInstitutionIds { get; }
    }
}
