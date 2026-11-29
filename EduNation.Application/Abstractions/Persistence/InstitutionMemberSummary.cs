namespace EduNation.Application.Abstractions.Persistence;

public sealed record InstitutionMemberSummary(
    string UserId,
    string Email,
    string PrimaryRole,
    string Status,
    DateTimeOffset CreatedAt,
    IReadOnlyCollection<string> Roles);

public sealed record InstitutionInvitationSummary(
    Guid Id,
    string Email,
    string RoleName,
    string Status,
    string InvitedByEmail,
    DateTimeOffset CreatedAt,
    DateTimeOffset ExpiresAt);
