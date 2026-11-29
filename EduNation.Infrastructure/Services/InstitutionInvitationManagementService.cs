using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using EduNation.Application.Abstractions.Persistence;
using EduNation.Domain.Entities;
using EduNation.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EduNation.Infrastructure.Services;

public sealed class InstitutionInvitationManagementService : IInstitutionInvitationManagementService
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<IdentityUser> _users;
    private readonly IDataProtector _emailProtector;

    public InstitutionInvitationManagementService(
        ApplicationDbContext db,
        UserManager<IdentityUser> users,
        IDataProtector emailProtector)
    {
        _db = db;
        _users = users;
        _emailProtector = emailProtector;
    }

    public async Task<IReadOnlyCollection<InstitutionInvitationSummary>> GetPendingAsync(
        Guid institutionId, CancellationToken cancellationToken)
    {
        var invitationQuery = _db.InstitutionInvitations.AsNoTracking()
            .Where(item => item.InstitutionId == institutionId);
        var invitations = _db.Database.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite"
            ? await invitationQuery.ToListAsync(cancellationToken)
            : await invitationQuery.OrderByDescending(item => item.CreatedAt)
                .Take(100).ToListAsync(cancellationToken);
        if (invitations.Count == 0) return [];

        var roleIds = invitations.Select(item => item.InstitutionRoleId).Distinct().ToArray();
        var roles = await _db.InstitutionRoles.AsNoTracking()
            .Where(item => item.InstitutionId == institutionId && roleIds.Contains(item.Id))
            .ToDictionaryAsync(item => item.Id, item => item.Name, cancellationToken);

        var inviterIds = invitations.Select(item => item.InvitedByUserId).Distinct().ToArray();
        var inviters = await _db.Users.AsNoTracking()
            .Where(item => inviterIds.Contains(item.Id))
            .ToDictionaryAsync(item => item.Id, item => item.Email ?? string.Empty, cancellationToken);

        var now = DateTimeOffset.UtcNow;
        return invitations
            .OrderByDescending(item => item.CreatedAt)
            .Take(100)
            .Select(item => new InstitutionInvitationSummary(
                item.Id,
                item.Email,
                roles.GetValueOrDefault(item.InstitutionRoleId, "Rol no disponible"),
                item.AcceptedAt.HasValue ? "Accepted"
                    : item.RevokedAt.HasValue ? "Revoked"
                    : item.ExpiresAt <= now ? "Expired"
                    : "Pending",
                inviters.GetValueOrDefault(item.InvitedByUserId, string.Empty),
                item.CreatedAt,
                item.ExpiresAt))
            .ToArray();
    }

    public async Task<InvitationOperationResult> CreateAsync(
        Guid institutionId, string inviterId, string? emailInput, Guid roleId,
        string? reason, bool ownerOnly, bool isSuperAdmin, string? publicBaseUrl,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(emailInput) || roleId == Guid.Empty)
            return new(InvitationOperationStatus.Invalid);
        var role = await _db.InstitutionRoles.SingleOrDefaultAsync(
            item => item.Id == roleId && item.InstitutionId == institutionId && item.IsActive,
            cancellationToken);
        if (role is null) return new(InvitationOperationStatus.Invalid);
        if (ownerOnly && role.NormalizedName != "OWNER")
            return new(InvitationOperationStatus.Invalid);
        if (ownerOnly && (string.IsNullOrWhiteSpace(reason)
            || reason.Trim().Length < 10 || reason.Trim().Length > 500))
            return new(InvitationOperationStatus.Invalid);
        if (!ownerOnly && role.NormalizedName == "OWNER" && !isSuperAdmin)
            return new(InvitationOperationStatus.Forbidden);

        var email = emailInput.Trim();
        if (email.Length > 256
            || !new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(email))
            return new(InvitationOperationStatus.Invalid);

        await using var transaction = await _db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable, cancellationToken);
        var now = DateTimeOffset.UtcNow;
        var normalizedEmail = email.ToUpperInvariant();
        var pending = await _db.InstitutionInvitations
            .Where(item => item.InstitutionId == institutionId
                && item.Email == normalizedEmail
                && item.AcceptedAt == null && item.RevokedAt == null)
            .Select(item => new { item.ExpiresAt })
            .ToListAsync(cancellationToken);
        if (pending.Any(item => item.ExpiresAt > now))
            return new(InvitationOperationStatus.Conflict);

        var rawToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));
        var tokenHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rawToken)));
        var invitation = new InstitutionInvitation(
            institutionId, email, tokenHash, role.Id, inviterId, now.AddDays(7));
        _db.InstitutionInvitations.Add(invitation);

        if (string.IsNullOrWhiteSpace(publicBaseUrl)
            || !Uri.TryCreate(publicBaseUrl, UriKind.Absolute, out var publicUri)
            || !string.IsNullOrEmpty(publicUri.UserInfo)
            || !string.IsNullOrEmpty(publicUri.Query)
            || !string.IsNullOrEmpty(publicUri.Fragment)
            || (publicUri.Scheme != Uri.UriSchemeHttps
                && !(publicUri.IsLoopback && publicUri.Scheme == Uri.UriSchemeHttp)))
            return new(InvitationOperationStatus.Invalid);

        var link = $"{publicBaseUrl.TrimEnd('/')}/accept-invitation#institutionId={institutionId}&token={Uri.EscapeDataString(rawToken)}";
        var htmlBody = $"<p>You have been invited to join an institution in EduNation.</p><p><a href=\"{System.Net.WebUtility.HtmlEncode(link)}\">Accept invitation</a></p><p>This link expires in 7 days and can only be used once.</p>";
        var protectedPayload = _emailProtector.Protect(JsonSerializer.Serialize(new
        {
            Subject = "You have been invited to EduNation",
            HtmlBody = htmlBody
        }));
        _db.EmailOutboxMessages.Add(new(
            institutionId, invitation.Id, email, protectedPayload, now.UtcDateTime, invitation.ExpiresAt.UtcDateTime));

        if (ownerOnly)
        {
            _db.SuperAdminAuditLogs.Add(new SuperAdminAuditLog(
                inviterId, institutionId, "InitialOwnerInvitationCreated",
                reason!.Trim(), metadata: $"InvitationId={invitation.Id}"));
        }
        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new(InvitationOperationStatus.Success, invitation.Id, invitation.Email,
            invitation.ExpiresAt, Token: null, EmailDelivered: false, EmailQueued: true);
    }

    public async Task<InvitationOperationStatus> RevokeAsync(
        Guid institutionId, Guid invitationId, CancellationToken cancellationToken)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable, cancellationToken);
        var invitation = await _db.InstitutionInvitations.SingleOrDefaultAsync(
            item => item.Id == invitationId && item.InstitutionId == institutionId,
            cancellationToken);
        if (invitation is null) return InvitationOperationStatus.NotFound;
        try { invitation.Revoke(DateTimeOffset.UtcNow); }
        catch (InvalidOperationException) { return InvitationOperationStatus.Conflict; }
        await _db.EmailOutboxMessages
            .Where(item => item.RelatedEntityId == invitationId && item.SentAt == null && item.DeadLetteredAt == null)
            .ExecuteUpdateAsync(update => update
                .SetProperty(item => item.DeadLetteredAt, DateTime.UtcNow)
                .SetProperty(item => item.LeaseId, (Guid?)null)
                .SetProperty(item => item.LeaseExpiresAt, (DateTime?)null)
                .SetProperty(item => item.LastError, "Invitation was revoked before email delivery."),
                cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return InvitationOperationStatus.Success;
    }

    public async Task<InvitationOperationResult> AcceptAsync(
        Guid institutionId, string? token, string? password, CancellationToken cancellationToken)
    {
        if (institutionId == Guid.Empty || string.IsNullOrWhiteSpace(token))
            return new(InvitationOperationStatus.Invalid);

        await using var transaction = await _db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable, cancellationToken);
        var tokenHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
        var invitation = await _db.InstitutionInvitations.SingleOrDefaultAsync(
            item => item.TokenHash == tokenHash && item.InstitutionId == institutionId,
            cancellationToken);
        if (invitation is null || !invitation.IsUsable(DateTimeOffset.UtcNow))
            return new(InvitationOperationStatus.Invalid);

        var active = await _db.Institutions.IgnoreQueryFilters()
            .AnyAsync(item => item.Id == invitation.InstitutionId && item.IsActive, cancellationToken);
        if (!active) return new(InvitationOperationStatus.InstitutionInactive);

        var user = await _users.FindByEmailAsync(invitation.Email);
        if (user is null)
        {
            if (string.IsNullOrWhiteSpace(password))
                return new(InvitationOperationStatus.PasswordRequired);
            user = new IdentityUser
            {
                UserName = invitation.Email,
                Email = invitation.Email,
                // The single-use invitation token was delivered to this address,
                // so accepting it also proves control of the invited mailbox.
                EmailConfirmed = true
            };
            var create = await _users.CreateAsync(user, password);
            if (!create.Succeeded)
                return new(InvitationOperationStatus.IdentityFailure,
                    Errors: create.Errors.Select(error => new IdentityOperationError(error.Code, error.Description)).ToArray());
        }
        else if (!user.EmailConfirmed)
        {
            // Possession of the single-use invitation token verifies the email address.
            user.EmailConfirmed = true;
            var update = await _users.UpdateAsync(user);
            if (!update.Succeeded)
                return new(InvitationOperationStatus.IdentityFailure,
                    Errors: update.Errors.Select(error => new IdentityOperationError(error.Code, error.Description)).ToArray());
        }

        var alreadyMember = await _db.UserInstitutions.IgnoreQueryFilters().AnyAsync(
            item => item.UserId == user.Id && item.InstitutionId == invitation.InstitutionId,
            cancellationToken);
        if (alreadyMember) return new(InvitationOperationStatus.Conflict);

        var role = await _db.InstitutionRoles.IgnoreQueryFilters().SingleAsync(
            item => item.Id == invitation.InstitutionRoleId
                && item.InstitutionId == invitation.InstitutionId,
            cancellationToken);
        if (!role.IsActive) return new(InvitationOperationStatus.RoleInactive);

        _db.UserInstitutions.Add(new UserInstitution(user.Id, invitation.InstitutionId, role.Name));
        _db.UserInstitutionRoles.Add(new UserInstitutionRole(user.Id, invitation.InstitutionId, role.Id));
        invitation.Accept(DateTimeOffset.UtcNow);
        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new(InvitationOperationStatus.Success, UserId: user.Id,
            Email: user.Email, RoleName: role.Name);
    }
}
