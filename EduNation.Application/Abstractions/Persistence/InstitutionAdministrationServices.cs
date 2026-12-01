using EduNation.Domain.Entities;

namespace EduNation.Application.Abstractions.Persistence;

public enum MemberManagementStatus
{
    Success,
    NotFound,
    Inactive,
    InvalidRoles,
    OwnerAssignmentRequiresSuperAdmin,
    AdminAssignmentRequiresOwner,
    RestrictedAccountType,
    LastOwner,
    NotOwner,
    InvalidOwnershipTransfer
}

public sealed record MemberRolesSnapshot(
    MembershipStatus Status,
    IReadOnlyCollection<MemberRoleSnapshot> Roles);

public sealed record MemberRoleSnapshot(Guid Id, string Name, bool IsSystem);

public interface IInstitutionMemberManagementService
{
    Task<MemberRolesSnapshot?> GetRolesAsync(Guid institutionId, string userId, CancellationToken cancellationToken);
    Task<MemberManagementStatus> ReplaceRolesAsync(Guid institutionId, string actingUserId, string userId,
        IReadOnlyCollection<Guid> roleIds, bool isSuperAdmin, CancellationToken cancellationToken);
    Task<MemberManagementStatus> TransferOwnershipAsync(Guid institutionId, string actingUserId,
        string targetUserId, CancellationToken cancellationToken);
    Task<MemberManagementStatus> SuspendAsync(Guid institutionId, string userId, CancellationToken cancellationToken);
    Task<MemberManagementStatus> ReactivateAsync(Guid institutionId, string userId, CancellationToken cancellationToken);
    Task<MemberManagementStatus> RevokeAsync(Guid institutionId, string userId, CancellationToken cancellationToken);
}

public enum InvitationOperationStatus
{
    Success,
    Invalid,
    Forbidden,
    NotFound,
    Conflict,
    EmailConfirmationRequired,
    PasswordRequired,
    InstitutionInactive,
    RoleInactive,
    IdentityFailure
}

public sealed record IdentityOperationError(string Code, string Description);

public sealed record InvitationOperationResult(
    InvitationOperationStatus Status,
    Guid? InvitationId = null,
    string? Email = null,
    DateTimeOffset? ExpiresAt = null,
    string? Token = null,
    bool EmailDelivered = false,
    string? UserId = null,
    string? RoleName = null,
    IReadOnlyCollection<IdentityOperationError>? Errors = null,
    bool EmailQueued = false);

public interface IInstitutionInvitationManagementService
{
    Task<IReadOnlyCollection<InstitutionInvitationSummary>> GetPendingAsync(Guid institutionId, CancellationToken cancellationToken);
    Task<InvitationOperationResult> CreateAsync(Guid institutionId, string inviterId, string? emailInput,
        Guid roleId, string? reason, bool ownerOnly, bool isSuperAdmin, string? publicBaseUrl,
        CancellationToken cancellationToken);
    Task<InvitationOperationStatus> RevokeAsync(Guid institutionId, Guid invitationId, CancellationToken cancellationToken);
    Task<InvitationOperationResult> AcceptAsync(Guid institutionId, string? token, string? password,
        CancellationToken cancellationToken);
}

public enum SuperAdminBootstrapStatus { Created, Disabled, Unauthorized, InvalidRequest, Conflict, Failed }

public sealed record SuperAdminBootstrapResult(
    SuperAdminBootstrapStatus Status,
    string? UserId = null,
    string? Email = null,
    IReadOnlyCollection<IdentityOperationError>? Errors = null);

public interface ISuperAdminBootstrapService
{
    Task<SuperAdminBootstrapResult> BootstrapAsync(string? configuredKey, string? bootstrapKey,
        string? email, string? password, CancellationToken cancellationToken);
}
