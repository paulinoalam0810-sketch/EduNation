namespace EduNation.Application.Abstractions.Tenancy
{
    public class DefaultTenantContext : IWritableTenantContext
    {
        private readonly Guid? _defaultInstitutionId;
        private Guid? _institutionOverride;

        public Guid? InstitutionId => _institutionOverride ?? _defaultInstitutionId;
        public string? UserId => null;
        public bool IsSuperAdmin { get; }
        public IReadOnlyCollection<Guid> AllowedInstitutionIds { get; }

        public DefaultTenantContext(Guid? institutionId = null, bool isSuperAdmin = false)
        {
            _defaultInstitutionId = institutionId;
            IsSuperAdmin = isSuperAdmin;
            AllowedInstitutionIds = institutionId.HasValue
                ? new[] { institutionId.Value }
                : Array.Empty<Guid>();
        }

        public void SetInstitutionOverride(Guid? institutionId)
        {
            if (institutionId == Guid.Empty)
                throw new ArgumentException("Institution override cannot be an empty identifier.", nameof(institutionId));

            _institutionOverride = institutionId;
        }
    }
}
