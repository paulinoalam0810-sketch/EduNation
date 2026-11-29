using System.Security.Claims;
using EduNation.Application.Abstractions.Tenancy;
using Microsoft.AspNetCore.Http;

namespace EduNation.Application.Tests.Infrastructure;

public class DefaultTenantContext : IWritableTenantContext
{
    private readonly Guid? _defaultInstitutionId;
    private readonly IHttpContextAccessor? _httpContextAccessor;
    private readonly bool _isSuperAdmin;
    private Guid? _institutionOverride;

    public Guid? InstitutionId
    {
        get
        {
            if (_institutionOverride.HasValue) return _institutionOverride;
            var context = _httpContextAccessor?.HttpContext;
            if (Guid.TryParse(context?.User.FindFirstValue("institution_id"), out var claimId))
                return claimId;
            if (Guid.TryParse(context?.Request.Headers["X-Institution-Id"], out var headerId))
                return headerId;
            if (Guid.TryParse(context?.Request.Query["institutionId"], out var queryId))
                return queryId;
            return _defaultInstitutionId;
        }
    }

    public string? UserId => _httpContextAccessor?.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);

    public bool IsSuperAdmin =>
        _isSuperAdmin || (_httpContextAccessor?.HttpContext?.User.IsInRole("SuperAdmin") ?? false);

    public IReadOnlyCollection<Guid> AllowedInstitutionIds =>
        InstitutionId.HasValue ? new[] { InstitutionId.Value } : Array.Empty<Guid>();

    public DefaultTenantContext(Guid? institutionId = null, bool isSuperAdmin = false)
        : this(institutionId, null, isSuperAdmin)
    {
    }

    public DefaultTenantContext(
        Guid? institutionId,
        IHttpContextAccessor? httpContextAccessor,
        bool isSuperAdmin = false)
    {
        _defaultInstitutionId = institutionId;
        _httpContextAccessor = httpContextAccessor;
        _isSuperAdmin = isSuperAdmin;
    }

    public void SetInstitutionOverride(Guid? institutionId)
    {
        if (institutionId == Guid.Empty)
            throw new ArgumentException("Institution override cannot be an empty identifier.", nameof(institutionId));

        _institutionOverride = institutionId;
    }
}
