namespace EduNation.Domain.Entities;

public sealed class AttendanceSession
{
    public Guid Id { get; private set; }
    public Guid InstitutionId { get; private set; }
    public Guid CourseSectionId { get; private set; }
    public DateOnly SessionDate { get; private set; }
    public TimeOnly StartTime { get; private set; }
    public string? Topic { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    private AttendanceSession() { }

    public AttendanceSession(Guid sectionId, DateOnly date, TimeOnly startTime, string? topic = null)
    {
        if (sectionId == Guid.Empty)
            throw new ArgumentException("Course section id is required.", nameof(sectionId));
        if (date == DateOnly.MinValue)
            throw new ArgumentException("Session date is required.", nameof(date));
        if (topic?.Trim().Length > 300)
            throw new ArgumentException("Session topic cannot exceed 300 characters.", nameof(topic));

        Id = Guid.NewGuid();
        CourseSectionId = sectionId;
        SessionDate = date;
        StartTime = startTime;
        Topic = string.IsNullOrWhiteSpace(topic) ? null : topic.Trim();
        CreatedAt = DateTimeOffset.UtcNow;
    }
}

public sealed class Guardian
{
    public Guid Id { get; private set; }
    public Guid InstitutionId { get; private set; }
    public string FirstName { get; private set; } = string.Empty;
    public string LastName { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string? PhoneNumber { get; private set; }
    public bool IsActive { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    private Guardian() { }
    public Guardian(string firstName,string lastName,string email,string? phoneNumber=null)
    {
        if(string.IsNullOrWhiteSpace(firstName)||firstName.Trim().Length>100) throw new ArgumentException("Guardian first name is required and cannot exceed 100 characters.",nameof(firstName));
        if(string.IsNullOrWhiteSpace(lastName)||lastName.Trim().Length>100) throw new ArgumentException("Guardian last name is required and cannot exceed 100 characters.",nameof(lastName));
        if(string.IsNullOrWhiteSpace(email)||email.Trim().Length>256||!new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(email.Trim())) throw new ArgumentException("A valid guardian email of at most 256 characters is required.",nameof(email));
        if(phoneNumber?.Trim().Length>32) throw new ArgumentException("Guardian phone number cannot exceed 32 characters.",nameof(phoneNumber));
        Id=Guid.NewGuid(); FirstName=firstName.Trim(); LastName=lastName.Trim(); Email=email.Trim().ToLowerInvariant(); PhoneNumber=string.IsNullOrWhiteSpace(phoneNumber)?null:phoneNumber.Trim(); IsActive=true; CreatedAt=DateTimeOffset.UtcNow;
    }
}

public sealed class StudentGuardian
{
    public Guid Id { get; private set; }
    public Guid InstitutionId { get; private set; }
    public Guid StudentId { get; private set; }
    public Guid GuardianId { get; private set; }
    public string Relationship { get; private set; } = string.Empty;
    public bool IsPrimary { get; private set; }
    public bool IsApproved { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    private StudentGuardian() { }
    public StudentGuardian(Guid studentId,Guid guardianId,string relationship,bool isPrimary=false)
    { if(studentId==Guid.Empty||guardianId==Guid.Empty||string.IsNullOrWhiteSpace(relationship)||relationship.Trim().Length>50) throw new ArgumentException("Valid student, guardian and relationship are required."); Id=Guid.NewGuid(); StudentId=studentId; GuardianId=guardianId; Relationship=relationship.Trim(); IsPrimary=isPrimary; CreatedAt=DateTimeOffset.UtcNow; }
    public void Approve()=>IsApproved=true;
}

public sealed class EnrollmentHistory
{
    public Guid Id { get; private set; }
    public Guid InstitutionId { get; private set; }
    public Guid EnrollmentId { get; private set; }
    public string Action { get; private set; } = string.Empty;
    public string? Notes { get; private set; }
    public DateTimeOffset OccurredAt { get; private set; }
    private EnrollmentHistory() { }
    public EnrollmentHistory(Guid enrollmentId,string action,string? notes=null)
    { if(enrollmentId==Guid.Empty||string.IsNullOrWhiteSpace(action)||action.Trim().Length>50) throw new ArgumentException("A valid enrollment and action of at most 50 characters are required."); if(notes?.Trim().Length>1000) throw new ArgumentException("Enrollment history notes cannot exceed 1000 characters.",nameof(notes)); Id=Guid.NewGuid(); EnrollmentId=enrollmentId; Action=action.Trim(); Notes=string.IsNullOrWhiteSpace(notes)?null:notes.Trim(); OccurredAt=DateTimeOffset.UtcNow; }
}

public sealed class StudentTransfer
{
    public Guid Id { get; private set; }
    public Guid InstitutionId { get; private set; }
    public Guid StudentId { get; private set; }
    public Guid FromCampusId { get; private set; }
    public Guid ToCampusId { get; private set; }
    public DateOnly EffectiveDate { get; private set; }
    public string? Reason { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    private StudentTransfer() { }
    public StudentTransfer(Guid studentId,Guid fromCampusId,Guid toCampusId,DateOnly effectiveDate,string? reason)
    { if(studentId==Guid.Empty||fromCampusId==Guid.Empty||toCampusId==Guid.Empty||fromCampusId==toCampusId||effectiveDate==DateOnly.MinValue) throw new ArgumentException("Valid student, distinct campuses and effective date are required."); if(reason?.Trim().Length>1000) throw new ArgumentException("Transfer reason cannot exceed 1000 characters.",nameof(reason)); Id=Guid.NewGuid(); StudentId=studentId; FromCampusId=fromCampusId; ToCampusId=toCampusId; EffectiveDate=effectiveDate; Reason=string.IsNullOrWhiteSpace(reason)?null:reason.Trim(); CreatedAt=DateTimeOffset.UtcNow; }
}
