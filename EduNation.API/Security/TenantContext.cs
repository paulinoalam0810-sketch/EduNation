using System.Security.Claims;
using EduNation.Application.Abstractions.Tenancy;

namespace EduNation.API.Security
{
    public class TenantContext : IWritableTenantContext
    {
        private readonly IHttpContextAccessor _httpContextAccessor;
        private Guid? _institutionOverride;

        public TenantContext(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        public string? UserId => _httpContextAccessor.HttpContext?.User?.FindFirstValue(ClaimTypes.NameIdentifier);

        public Guid? InstitutionId
        {
            get
            {
                if (_institutionOverride.HasValue) return _institutionOverride;
                var context = _httpContextAccessor.HttpContext;
                if (context is null) return null;

                // The switch endpoint validates membership before issuing a token for this requested scope.
                var path = context.Request.Path.Value ?? string.Empty;
                if (path.Equals("/api/auth/switch-institution", StringComparison.OrdinalIgnoreCase)
                    && Guid.TryParse(context.Request.Headers["X-Institution-Id"], out var switchedInstitutionId)
                    && switchedInstitutionId != Guid.Empty)
                {
                    return switchedInstitutionId;
                }

                var value = context.User?.FindFirstValue("institution_id");
                if (Guid.TryParse(value, out var id) && id != Guid.Empty)
                {
                    return id;
                }

                // These authentication flows validate the supplied membership/password/token before issuing access.
                var mayUseRequestedScope =
                    path.Equals("/api/auth/login", StringComparison.OrdinalIgnoreCase)
                    || path.Equals("/api/auth/refresh", StringComparison.OrdinalIgnoreCase)
                    || path.Equals("/api/auth/mfa/setup", StringComparison.OrdinalIgnoreCase);

                if (mayUseRequestedScope
                    && Guid.TryParse(context.Request.Headers["X-Institution-Id"], out var requestedInstitutionId)
                    && requestedInstitutionId != Guid.Empty)
                {
                    return requestedInstitutionId;
                }

                // Invitation acceptance is anonymous but the high-entropy invitation token is the authorization proof.
                if (path.Equals("/api/invitations/accept", StringComparison.OrdinalIgnoreCase)
                    && Guid.TryParse(context.Request.Query["institutionId"], out var invitationInstitutionId)
                    && invitationInstitutionId != Guid.Empty)
                {
                    return invitationInstitutionId;
                }

                return null;
            }
        }

        public void SetInstitutionOverride(Guid? institutionId)
        {
            if (institutionId == Guid.Empty)
                throw new ArgumentException("Institution override cannot be an empty identifier.", nameof(institutionId));

            _institutionOverride = institutionId;
        }

        public bool IsSuperAdmin
        {
            get
            {
                return _httpContextAccessor.HttpContext?.User?.IsInRole("SuperAdmin") == true;
            }
        }

        public IReadOnlyCollection<Guid> AllowedInstitutionIds
        {
            get
            {
                var values = _httpContextAccessor.HttpContext?.User?.FindAll("institution_ids")
                    .Select(c => Guid.TryParse(c.Value, out var id) ? id : Guid.Empty)
                    .Where(id => id != Guid.Empty)
                    .ToList();

                return values ?? new List<Guid>();
            }
        }
    }
}
