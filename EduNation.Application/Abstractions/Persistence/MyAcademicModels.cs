namespace EduNation.Application.Abstractions.Persistence;

public sealed record MyAcademicSectionSummary(
    Guid Id, string Code, string? Name, string Course, Guid AcademicPeriodId);

public sealed record MyAcademicTeacherSectionSummary(
    Guid Id, string Code, string? Name, string Course, Guid AcademicPeriodId, int Capacity);

public sealed record MyAcademicGuardianStudentSummary(
    Guid Id, string FirstName, string LastName, string Relationship, bool IsPrimary);

public sealed record MyAcademicRosterStudentSummary(
    Guid EnrollmentId, Guid StudentId, string FirstName, string LastName);
