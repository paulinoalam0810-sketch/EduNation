namespace EduNation.Domain.Entities;

public sealed class InstitutionDataRetentionPolicy
{
    public Guid InstitutionId { get; private set; }
    public int? AcademicRecordsRetentionYears { get; private set; }
    public int? FinancialRecordsRetentionYears { get; private set; }
    public int? DocumentRetentionYears { get; private set; }
    public int? InactiveAccountRetentionDays { get; private set; }
    public string? PolicyNotes { get; private set; }
    public string UpdatedByUserId { get; private set; } = string.Empty;
    public DateTimeOffset UpdatedAt { get; private set; }

    private InstitutionDataRetentionPolicy() { }

    public InstitutionDataRetentionPolicy(Guid institutionId, string updatedByUserId)
    {
        if (institutionId == Guid.Empty) throw new ArgumentException("Institution is required.", nameof(institutionId));
        InstitutionId = institutionId;
        Update(null, null, null, null, null, updatedByUserId);
    }

    public void Update(int? academicYears, int? financialYears, int? documentYears, int? inactiveDays, string? notes, string updatedByUserId)
    {
        ValidateRange(academicYears, 1, 100, nameof(academicYears));
        ValidateRange(financialYears, 1, 100, nameof(financialYears));
        ValidateRange(documentYears, 1, 100, nameof(documentYears));
        ValidateRange(inactiveDays, 1, 36500, nameof(inactiveDays));
        if (notes?.Length > 2000) throw new ArgumentException("Policy notes cannot exceed 2000 characters.", nameof(notes));
        if (string.IsNullOrWhiteSpace(updatedByUserId)) throw new ArgumentException("Updater is required.", nameof(updatedByUserId));
        AcademicRecordsRetentionYears = academicYears;
        FinancialRecordsRetentionYears = financialYears;
        DocumentRetentionYears = documentYears;
        InactiveAccountRetentionDays = inactiveDays;
        PolicyNotes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        UpdatedByUserId = updatedByUserId;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    private static void ValidateRange(int? value, int min, int max, string name)
    {
        if (value.HasValue && (value.Value < min || value.Value > max))
            throw new ArgumentOutOfRangeException(name, $"Value must be between {min} and {max}.");
    }
}
