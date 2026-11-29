using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using EduNation.Domain.Entities;
using EduNation.Infrastructure.Persistence;

namespace EduNation.API.Security;

public sealed class TenantAccessMiddleware
{
    private readonly RequestDelegate _next;

    public TenantAccessMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(
        HttpContext context,
        ApplicationDbContext dbContext,
        UserManager<IdentityUser> userManager)
    {
        if (context.GetEndpoint()?.Metadata.GetMetadata<IAllowAnonymous>() is not null)
        {
            await _next(context);
            return;
        }

        if (context.User.Identity?.IsAuthenticated != true)
        {
            await _next(context);
            return;
        }

        var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return;
        }

        var user = await userManager.FindByIdAsync(userId);
        if (user is null)
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return;
        }

        var tokenSecurityStamp = context.User.FindFirstValue("security_stamp");
        if (string.IsNullOrWhiteSpace(tokenSecurityStamp)
            || !string.Equals(tokenSecurityStamp, user.SecurityStamp, StringComparison.Ordinal))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return;
        }

        var isSuperAdmin = await userManager.IsInRoleAsync(user, "SuperAdmin");
        var institutionClaim = context.User.FindFirstValue("institution_id");
        var isGlobalInstitutionMetadataRoute =
            context.Request.Path.Equals("/api/institutions", StringComparison.OrdinalIgnoreCase)
            && (HttpMethods.IsGet(context.Request.Method) || HttpMethods.IsPost(context.Request.Method));

        if (string.IsNullOrWhiteSpace(institutionClaim))
        {
            var isGlobalSuperAdminRoute =
                context.Request.Path.StartsWithSegments("/api/superadmin", StringComparison.OrdinalIgnoreCase);
            var isGlobalAuthRoute =
                context.Request.Path.StartsWithSegments("/api/auth", StringComparison.OrdinalIgnoreCase);

            if (isSuperAdmin && (isGlobalInstitutionMetadataRoute || isGlobalSuperAdminRoute || isGlobalAuthRoute))
            {
                await _next(context);
                return;
            }

            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }

        if (!Guid.TryParse(institutionClaim, out var institutionId) || institutionId == Guid.Empty)
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }

        var institutionIsActive = await dbContext.Institutions
            .AsNoTracking()
            .AnyAsync(institution => institution.Id == institutionId && institution.IsActive, context.RequestAborted);

        if (!institutionIsActive)
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }

        var membership = await dbContext.UserInstitutions
            .AsNoTracking()
            .SingleOrDefaultAsync(
                item => item.UserId == userId && item.InstitutionId == institutionId,
                context.RequestAborted);

        var tokenRole = context.User.FindFirstValue("institution_role") ?? context.User.FindFirst(ClaimTypes.Role)?.Value;
        var grantValue = context.User.FindFirstValue("superadmin_access_id");
        var hasValidSuperAdminGrant = false;

        if (Guid.TryParse(grantValue, out var grantId))
        {
            var grant = await dbContext.SuperAdminAccessGrants.AsNoTracking()
                .SingleOrDefaultAsync(item => item.Id == grantId
                    && item.UserId == userId
                    && item.InstitutionId == institutionId
                    && item.RevokedAt == null,
                    context.RequestAborted);
            hasValidSuperAdminGrant = grant is not null && grant.ExpiresAt > DateTimeOffset.UtcNow;
            if (!hasValidSuperAdminGrant)
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return;
            }
        }

        var tokenHasSuperAdminRole = context.User.IsInRole("SuperAdmin");
        if (tokenHasSuperAdminRole && !hasValidSuperAdminGrant)
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }

        if (membership is null)
        {
            if (!isSuperAdmin
                || !string.Equals(tokenRole, "SuperAdmin", StringComparison.Ordinal)
                || !hasValidSuperAdminGrant)
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return;
            }
        }
        else
        {
            if (membership.Status != MembershipStatus.Active)
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return;
            }

            var currentRoles = await (
                from assignment in dbContext.UserInstitutionRoles
                join role in dbContext.InstitutionRoles on assignment.InstitutionRoleId equals role.Id
                where assignment.UserId == userId
                    && assignment.InstitutionId == institutionId
                    && role.IsActive
                select role.Name).ToListAsync(context.RequestAborted);

            var tokenRoles = context.User.FindAll(ClaimTypes.Role)
                .Select(claim => claim.Value)
                .Where(role => !string.Equals(role, "SuperAdmin", StringComparison.Ordinal))
                .ToHashSet(StringComparer.Ordinal);

            if (currentRoles.Count > 0)
            {
                if (!currentRoles.Contains(membership.Role, StringComparer.Ordinal)
                    || !tokenRoles.SetEquals(currentRoles))
                {
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    return;
                }
            }
            else if (!string.Equals(membership.Role, tokenRole, StringComparison.Ordinal))
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return;
            }
        }

        await _next(context);
    }
}
