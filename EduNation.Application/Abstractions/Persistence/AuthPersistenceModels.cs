namespace EduNation.Application.Abstractions.Persistence;

public sealed record ActiveInstitutionMembership(
    Guid InstitutionId, string Name, string Code, IReadOnlyCollection<string> RoleNames);
