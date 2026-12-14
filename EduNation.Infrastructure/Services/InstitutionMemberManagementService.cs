using EduNation.Application.Abstractions.Persistence;
using EduNation.Domain.Entities;
using EduNation.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EduNation.Infrastructure.Services;

public sealed class InstitutionMemberManagementService : IInstitutionMemberManagementService
{
    private readonly ApplicationDbContext _db;
    private readonly IRefreshTokenRevoker _refreshTokens;
    private readonly UserManager<IdentityUser> _users;

    public InstitutionMemberManagementService(
        ApplicationDbContext db,
        IRefreshTokenRevoker refreshTokens,
        UserManager<IdentityUser> users)
    {
        _db = db;
        _refreshTokens = refreshTokens;
        _users = users;
    }

    public async Task<MemberRolesSnapshot?> GetRolesAsync(
        Guid institutionId, string userId, CancellationToken cancellationToken)
    {
        var membership = await _db.UserInstitutions.SingleOrDefaultAsync(
            item => item.InstitutionId == institutionId && item.UserId == userId,
            cancellationToken);
        if (membership is null) return null;

        var roles = await (
            from assignment in _db.UserInstitutionRoles
            join role in _db.InstitutionRoles on assignment.InstitutionRoleId equals role.Id
            where assignment.UserId == userId
                && assignment.InstitutionId == institutionId
                && role.IsActive
            orderby role.Name
            select new MemberRoleSnapshot(role.Id, role.Name, role.IsSystem))
            .ToListAsync(cancellationToken);

        return new MemberRolesSnapshot(membership.Status, roles);
    }

    public async Task<MemberManagementStatus> ReplaceRolesAsync(
        Guid institutionId, string actingUserId, string userId, IReadOnlyCollection<Guid> roleIds,
        bool isSuperAdmin, CancellationToken cancellationToken)
    {
        if (roleIds is null || roleIds.Count != 1)
            return MemberManagementStatus.InvalidRoles;

        await using var transaction = await _db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable, cancellationToken);

        var membership = await _db.UserInstitutions.SingleOrDefaultAsync(
            item => item.InstitutionId == institutionId && item.UserId == userId,
            cancellationToken);
        if (membership is null) return MemberManagementStatus.NotFound;
        if (membership.Status != MembershipStatus.Active) return MemberManagementStatus.Inactive;

        var requestedIds = roleIds.Distinct().ToHashSet();
        var roles = await _db.InstitutionRoles
            .Where(role => role.InstitutionId == institutionId
                && role.IsActive && requestedIds.Contains(role.Id))
            .ToListAsync(cancellationToken);
        if (roles.Count != requestedIds.Count) return MemberManagementStatus.InvalidRoles;
        var current = await _db.UserInstitutionRoles
            .Where(item => item.UserId == userId && item.InstitutionId == institutionId)
            .ToListAsync(cancellationToken);

        var currentlyOwner = await (
            from assignment in _db.UserInstitutionRoles
            join role in _db.InstitutionRoles on assignment.InstitutionRoleId equals role.Id
            where assignment.UserId == userId && assignment.InstitutionId == institutionId
                && role.NormalizedName == "OWNER"
            select role.Id).AnyAsync(cancellationToken);
        var willBeOwner = roles.Any(role => role.NormalizedName == "OWNER");
        var willBeAdmin = roles.Any(role => role.NormalizedName == "ADMIN");
        if (willBeOwner && !currentlyOwner)
        {
            var previousRoleId = current.Select(item => (Guid?)item.InstitutionRoleId).FirstOrDefault();
            membership.SetPreviousRoleId(previousRoleId);
        }
        else if (!willBeOwner)
        {
            membership.SetPreviousRoleId(null);
        }
        if ((willBeOwner || willBeAdmin)
            && !string.Equals(membership.AccountType, "Staff", StringComparison.OrdinalIgnoreCase))
            return MemberManagementStatus.RestrictedAccountType;

        var actingUserIsOwner = await (
            from assignment in _db.UserInstitutionRoles
            join role in _db.InstitutionRoles on assignment.InstitutionRoleId equals role.Id
            where assignment.UserId == actingUserId
                && assignment.InstitutionId == institutionId
                && role.InstitutionId == institutionId
                && role.NormalizedName == "OWNER"
                && role.IsActive
            select role.Id).AnyAsync(cancellationToken);

        if (willBeOwner && !currentlyOwner && !isSuperAdmin)
            return MemberManagementStatus.OwnerAssignmentRequiresSuperAdmin;

        // A generic members.manage permission must never be sufficient to promote a user to Admin.
        // Only an existing Owner or a globally authorized SuperAdmin can grant that role.
        if (willBeAdmin && !actingUserIsOwner && !isSuperAdmin)
            return MemberManagementStatus.AdminAssignmentRequiresOwner;

        if (currentlyOwner && !willBeOwner && await CountActiveOwnersAsync(institutionId, cancellationToken) <= 1)
            return MemberManagementStatus.LastOwner;

        _db.UserInstitutionRoles.RemoveRange(current);
        foreach (var role in roles)
            _db.UserInstitutionRoles.Add(new UserInstitutionRole(userId, institutionId, role.Id));

        var primaryRole = roles.FirstOrDefault(role => role.NormalizedName == "OWNER")
            ?? roles.FirstOrDefault(role => role.NormalizedName == "ADMIN")
            ?? roles.FirstOrDefault(role => role.NormalizedName == "COORDINATOR")
            ?? roles.First();
        membership.ChangeLegacyRole(primaryRole.Name);

        await InvalidateSessionsAsync(userId, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return MemberManagementStatus.Success;
    }

    public async Task<MemberManagementStatus> TransferOwnershipAsync(
        Guid institutionId, string actingUserId, string targetUserId, CancellationToken cancellationToken)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable, cancellationToken);

        var actingMembership = await _db.UserInstitutions.SingleOrDefaultAsync(
            item => item.InstitutionId == institutionId && item.UserId == actingUserId,
            cancellationToken);
        if (actingMembership?.Status != MembershipStatus.Active)
            return MemberManagementStatus.NotOwner;

        var ownerRole = await _db.InstitutionRoles.SingleOrDefaultAsync(
            role => role.InstitutionId == institutionId && role.NormalizedName == "OWNER" && role.IsActive,
            cancellationToken);
        if (ownerRole is null) return MemberManagementStatus.InvalidRoles;

        var actingOwnerAssignment = await _db.UserInstitutionRoles.SingleOrDefaultAsync(
            item => item.UserId == actingUserId && item.InstitutionId == institutionId
                && item.InstitutionRoleId == ownerRole.Id,
            cancellationToken);
        if (actingOwnerAssignment is null) return MemberManagementStatus.NotOwner;
        if (string.IsNullOrWhiteSpace(targetUserId) || actingUserId == targetUserId)
            return MemberManagementStatus.InvalidOwnershipTransfer;

        var targetMembership = await _db.UserInstitutions.SingleOrDefaultAsync(
            item => item.InstitutionId == institutionId && item.UserId == targetUserId,
            cancellationToken);
        if (targetMembership?.Status != MembershipStatus.Active)
            return MemberManagementStatus.InvalidOwnershipTransfer;
        if (!string.Equals(targetMembership.AccountType, "Staff", StringComparison.OrdinalIgnoreCase))
            return MemberManagementStatus.InvalidOwnershipTransfer;

        // Keep exactly one active role while remembering the role to restore when ownership is transferred away.
        var targetAssignments = await _db.UserInstitutionRoles
            .Where(item => item.UserId == targetUserId && item.InstitutionId == institutionId)
            .ToListAsync(cancellationToken);
        if (!targetAssignments.Any(item => item.InstitutionRoleId == ownerRole.Id))
        {
            var targetPreviousAssignment = targetAssignments.FirstOrDefault();
            targetMembership.SetPreviousRoleId(targetPreviousAssignment?.InstitutionRoleId);
        }
        _db.UserInstitutionRoles.RemoveRange(targetAssignments);
        _db.UserInstitutionRoles.Add(new UserInstitutionRole(targetUserId, institutionId, ownerRole.Id));

        var actingAssignments = await _db.UserInstitutionRoles
            .Where(item => item.UserId == actingUserId && item.InstitutionId == institutionId)
            .ToListAsync(cancellationToken);
        _db.UserInstitutionRoles.RemoveRange(actingAssignments);

        var restoredRole = actingMembership.PreviousRoleId.HasValue
            ? await _db.InstitutionRoles.SingleOrDefaultAsync(
                role => role.InstitutionId == institutionId
                    && role.Id == actingMembership.PreviousRoleId.Value
                    && role.NormalizedName != "OWNER"
                    && role.IsActive,
                cancellationToken)
            : null;
        var actingRole = restoredRole ?? await _db.InstitutionRoles.SingleOrDefaultAsync(
            role => role.InstitutionId == institutionId && role.NormalizedName == "ADMIN" && role.IsActive,
            cancellationToken);
        if (actingRole is null) return MemberManagementStatus.InvalidRoles;

        actingMembership.SetPreviousRoleId(null);
        _db.UserInstitutionRoles.Add(new UserInstitutionRole(actingUserId, institutionId, actingRole.Id));
        actingMembership.ChangeLegacyRole(actingRole.Name);
        targetMembership.ChangeLegacyRole(ownerRole.Name);
        await _db.SaveChangesAsync(cancellationToken);
        await InvalidateSessionsAsync(actingUserId, cancellationToken);
        await InvalidateSessionsAsync(targetUserId, cancellationToken);

        await transaction.CommitAsync(cancellationToken);
        return MemberManagementStatus.Success;
    }

    public Task<MemberManagementStatus> SuspendAsync(
        Guid institutionId, string userId, CancellationToken cancellationToken)
        => ChangeMembershipStatusAsync(institutionId, userId, MembershipChange.Suspend, cancellationToken);

    public Task<MemberManagementStatus> ReactivateAsync(
        Guid institutionId, string userId, CancellationToken cancellationToken)
        => ChangeMembershipStatusAsync(institutionId, userId, MembershipChange.Reactivate, cancellationToken);

    public Task<MemberManagementStatus> RevokeAsync(
        Guid institutionId, string userId, CancellationToken cancellationToken)
        => ChangeMembershipStatusAsync(institutionId, userId, MembershipChange.Revoke, cancellationToken);

    private async Task<MemberManagementStatus> ChangeMembershipStatusAsync(
        Guid institutionId, string userId, MembershipChange change, CancellationToken cancellationToken)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable, cancellationToken);

        var membership = await _db.UserInstitutions.SingleOrDefaultAsync(
            item => item.InstitutionId == institutionId && item.UserId == userId,
            cancellationToken);
        if (membership is null) return MemberManagementStatus.NotFound;

        var isOwner = await (
            from assignment in _db.UserInstitutionRoles
            join role in _db.InstitutionRoles on assignment.InstitutionRoleId equals role.Id
            where assignment.UserId == userId && assignment.InstitutionId == institutionId
                && role.NormalizedName == "OWNER"
            select role.Id).AnyAsync(cancellationToken);

        if (change is MembershipChange.Suspend or MembershipChange.Revoke
            && membership.Status == MembershipStatus.Active
            && isOwner
            && await CountActiveOwnersAsync(institutionId, cancellationToken) <= 1)
            return MemberManagementStatus.LastOwner;

        try
        {
            switch (change)
            {
                case MembershipChange.Suspend:
                    if (membership.Status != MembershipStatus.Active) return MemberManagementStatus.Inactive;
                    membership.Suspend(DateTimeOffset.UtcNow);
                    break;
                case MembershipChange.Reactivate:
                    membership.Reactivate();
                    break;
                case MembershipChange.Revoke:
                    membership.Revoke(DateTimeOffset.UtcNow);
                    break;
            }
        }
        catch (InvalidOperationException)
        {
            return MemberManagementStatus.Inactive;
        }

        await InvalidateSessionsAsync(userId, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return MemberManagementStatus.Success;
    }

    private Task<int> CountActiveOwnersAsync(Guid institutionId, CancellationToken cancellationToken)
        => (
            from assignment in _db.UserInstitutionRoles
            join role in _db.InstitutionRoles on assignment.InstitutionRoleId equals role.Id
            join member in _db.UserInstitutions
                on new { assignment.UserId, assignment.InstitutionId }
                equals new { member.UserId, member.InstitutionId }
            where assignment.InstitutionId == institutionId
                && role.NormalizedName == "OWNER"
                && member.Status == MembershipStatus.Active
            select assignment.UserId).Distinct().CountAsync(cancellationToken);

    private async Task InvalidateSessionsAsync(string userId, CancellationToken cancellationToken)
    {
        var user = await _users.FindByIdAsync(userId)
            ?? throw new InvalidOperationException("The identity account for this membership no longer exists.");
        var result = await _users.UpdateSecurityStampAsync(user);
        if (!result.Succeeded)
            throw new InvalidOperationException("Could not invalidate the user's active authentication sessions.");
        await _refreshTokens.RevokeAllAsync(userId, cancellationToken);
    }

    private enum MembershipChange { Suspend, Reactivate, Revoke }
}