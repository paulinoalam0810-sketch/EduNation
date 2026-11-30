using System.Security.Claims;
using EduNation.Domain.Entities;
using EduNation.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace EduNation.API.Security;

public sealed class PermissionAuthorizationHandler : AuthorizationHandler<PermissionRequirement>
{
    private readonly ApplicationDbContext _dbContext;

    public PermissionAuthorizationHandler(ApplicationDbContext dbContext) => _dbContext = dbContext;

    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        PermissionRequirement requirement)
    {
        var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        var institutionValue = context.User.FindFirstValue("institution_id");

        if (string.IsNullOrWhiteSpace(userId)
            || !Guid.TryParse(institutionValue, out var institutionId)
            || institutionId == Guid.Empty)
            return;

        if (context.User.IsInRole("SuperAdmin")
            && Guid.TryParse(context.User.FindFirstValue("superadmin_access_id"), out var grantId))
        {
            var grant = await _dbContext.SuperAdminAccessGrants.AsNoTracking()
                .SingleOrDefaultAsync(item => item.Id == grantId
                    && item.UserId == userId
                    && item.InstitutionId == institutionId
                    && item.RevokedAt == null);
            if (grant is not null && grant.ExpiresAt > DateTimeOffset.UtcNow)
                context.Succeed(requirement);
            return;
        }

        var membershipIsActive = await _dbContext.UserInstitutions
            .AnyAsync(membership =>
                membership.UserId == userId
                && membership.InstitutionId == institutionId
                && membership.Status == MembershipStatus.Active);

        if (!membershipIsActive) return;

        // Learner, teacher and guardian accounts must use identity-bound self-service routes.
        // They must not inherit institution-wide grade/attendance visibility from a broad role permission.
        var roles = context.User.FindAll(ClaimTypes.Role).Select(claim => claim.Value).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var hasAdministrativeRole = roles.Overlaps(["Owner", "Admin", "Coordinator"]);
        if (requirement.PermissionCode == "institution.settings.manage")
        {
            var isInstitutionAdministrator = await (
                from assignment in _dbContext.UserInstitutionRoles
                join role in _dbContext.InstitutionRoles on assignment.InstitutionRoleId equals role.Id
                where assignment.UserId == userId
                    && assignment.InstitutionId == institutionId
                    && role.InstitutionId == institutionId
                    && role.IsActive
                    && (role.NormalizedName == "OWNER" || role.NormalizedName == "ADMIN")
                select role.Id).AnyAsync();

            if (isInstitutionAdministrator)
            {
                context.Succeed(requirement);
                return;
            }
        }

        // Learners and guardians only use identity-bound self-service routes.
        // Teachers may read course catalog data; other access is section-scoped.
        if (!hasAdministrativeRole && roles.Overlaps(["Student", "Guardian", "Parent"]))
            return;

        if (!hasAdministrativeRole && roles.Contains("Teacher")
            && !string.Equals(requirement.PermissionCode, "courses.read", StringComparison.Ordinal))
            return;

        var hasPermission = await (
            from assignment in _dbContext.UserInstitutionRoles
            join role in _dbContext.InstitutionRoles on assignment.InstitutionRoleId equals role.Id
            join rolePermission in _dbContext.InstitutionRolePermissions on role.Id equals rolePermission.InstitutionRoleId
            where assignment.UserId == userId
                && assignment.InstitutionId == institutionId
                && role.InstitutionId == institutionId
                && role.IsActive
                && rolePermission.InstitutionId == institutionId
                && rolePermission.PermissionCode == requirement.PermissionCode
            select role.Id).AnyAsync();

        if (hasPermission) context.Succeed(requirement);
    }
}
