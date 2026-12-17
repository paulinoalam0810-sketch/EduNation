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

        var membershipRole = await _dbContext.UserInstitutions
            .Where(membership => membership.UserId == userId
                && membership.InstitutionId == institutionId
                && membership.Status == MembershipStatus.Active)
            .Select(membership => membership.AccountType)
            .SingleOrDefaultAsync();

        if (string.IsNullOrWhiteSpace(membershipRole)) return;

        // Account classification is stored separately from effective authorization roles.
        // Replacing a Student/Teacher/Guardian role with a custom role must not elevate the account.
        var accountType = membershipRole.Trim();
        if (accountType.Equals("Student", StringComparison.OrdinalIgnoreCase)
            || (accountType.Equals("Tutor", StringComparison.OrdinalIgnoreCase) || accountType.Equals("Guardian", StringComparison.OrdinalIgnoreCase))
            || accountType.Equals("Parent", StringComparison.OrdinalIgnoreCase))
            return;

        if (accountType.Equals("Teacher", StringComparison.OrdinalIgnoreCase)
            && requirement.PermissionCode is not ("courses.read" or "messages.read" or "messages.send"))
            return;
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
