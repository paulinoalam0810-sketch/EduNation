namespace EduNation.Domain.Entities.Finance;

public sealed class StudentCharge
{
    public Guid Id { get; private set; }
    public Guid InstitutionId { get; private set; }
    public Guid StudentId { get; private set; }
    public Guid FeeConceptId { get; private set; }
    public Guid? AcademicPeriodId { get; private set; }
    public string Description { get; private set; } = string.Empty;
    public string CurrencyCode { get; private set; } = string.Empty;
    public decimal Amount { get; private set; }
    public decimal AdjustedAmount { get; private set; }
    public decimal PaidAmount { get; private set; }
    public decimal Balance => Amount - AdjustedAmount - PaidAmount;
    public DateOnly DueDate { get; private set; }
    public StudentChargeStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public Guid ConcurrencyStamp { get; private set; }

    private StudentCharge() { }

    public StudentCharge(
        Guid studentId,
        Guid feeConceptId,
        Guid? academicPeriodId,
        string description,
        decimal amount,
        string currencyCode,
        DateOnly dueDate)
    {
        if (studentId == Guid.Empty) throw new ArgumentException("Student id is required.", nameof(studentId));
        if (feeConceptId == Guid.Empty) throw new ArgumentException("Fee concept id is required.", nameof(feeConceptId));
        if (academicPeriodId == Guid.Empty) throw new ArgumentException("Academic period id cannot be empty.", nameof(academicPeriodId));
        if (string.IsNullOrWhiteSpace(description) || description.Trim().Length > 250)
            throw new ArgumentException("Charge description is required and cannot exceed 250 characters.", nameof(description));
        var normalizedAmount = decimal.Round(amount, 2, MidpointRounding.AwayFromZero);
        if (normalizedAmount <= 0) throw new ArgumentOutOfRangeException(nameof(amount), "Charge amount must be at least 0.01.");
        if (string.IsNullOrWhiteSpace(currencyCode) || currencyCode.Trim().Length != 3
            || !currencyCode.Trim().All(char.IsAsciiLetter))
            throw new ArgumentException("A valid three-letter currency code is required.", nameof(currencyCode));
        if (dueDate == DateOnly.MinValue) throw new ArgumentException("Due date is required.", nameof(dueDate));

        Id = Guid.NewGuid();
        StudentId = studentId;
        FeeConceptId = feeConceptId;
        AcademicPeriodId = academicPeriodId;
        Description = description.Trim();
        Amount = normalizedAmount;
        CurrencyCode = currencyCode.Trim().ToUpperInvariant();
        DueDate = dueDate;
        CreatedAt = DateTimeOffset.UtcNow;
        ConcurrencyStamp = Guid.NewGuid();
        Status = StudentChargeStatus.Open;
    }

    public void ApplyAdjustment(decimal amount)
    {
        var normalizedAmount = decimal.Round(amount, 2, MidpointRounding.AwayFromZero);
        if (normalizedAmount <= 0) throw new ArgumentOutOfRangeException(nameof(amount));
        if (normalizedAmount > Balance) throw new InvalidOperationException("Adjustment cannot exceed the outstanding balance.");
        AdjustedAmount += normalizedAmount;
        RefreshStatus();
        ConcurrencyStamp = Guid.NewGuid();
    }

    public void ApplyPayment(decimal amount)
    {
        var normalizedAmount = decimal.Round(amount, 2, MidpointRounding.AwayFromZero);
        if (normalizedAmount <= 0) throw new ArgumentOutOfRangeException(nameof(amount));
        if (normalizedAmount > Balance) throw new InvalidOperationException("Payment allocation cannot exceed the outstanding balance.");
        PaidAmount += normalizedAmount;
        RefreshStatus();
        ConcurrencyStamp = Guid.NewGuid();
    }

    private void RefreshStatus()
    {
        if (Balance == 0)
            Status = PaidAmount == 0 ? StudentChargeStatus.Waived : StudentChargeStatus.Paid;
        else if (PaidAmount > 0)
            Status = StudentChargeStatus.PartiallyPaid;
        else
            Status = StudentChargeStatus.Open;
    }
}
