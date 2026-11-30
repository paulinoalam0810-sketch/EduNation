namespace EduNation.Domain.Entities.Finance;

public sealed class StudentPayment
{
    public Guid Id { get; private set; }
    public Guid InstitutionId { get; private set; }
    public Guid StudentId { get; private set; }
    public string ReceiptNumber { get; private set; } = string.Empty;
    public DateOnly PaymentDate { get; private set; }
    public decimal Amount { get; private set; }
    public string CurrencyCode { get; private set; } = string.Empty;
    public PaymentMethod Method { get; private set; }
    public string? Reference { get; private set; }
    public string? Notes { get; private set; }
    public string CreatedByUserId { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; private set; }

    private StudentPayment() { }

    public StudentPayment(Guid studentId, decimal amount, string currencyCode, PaymentMethod method,
        DateOnly paymentDate, string createdByUserId, string? reference, string? notes)
    {
        if (studentId == Guid.Empty) throw new ArgumentException("Student id is required.", nameof(studentId));
        var normalizedAmount = decimal.Round(amount, 2, MidpointRounding.AwayFromZero);
        if (normalizedAmount <= 0) throw new ArgumentOutOfRangeException(nameof(amount));
        if (string.IsNullOrWhiteSpace(currencyCode) || currencyCode.Trim().Length != 3
            || !currencyCode.Trim().All(char.IsAsciiLetter))
            throw new ArgumentException("A valid three-letter currency code is required.", nameof(currencyCode));
        if (!Enum.IsDefined(method)) throw new ArgumentOutOfRangeException(nameof(method));
        if (paymentDate == DateOnly.MinValue) throw new ArgumentException("Payment date is required.", nameof(paymentDate));
        if (string.IsNullOrWhiteSpace(createdByUserId)) throw new ArgumentException("Creator user id is required.", nameof(createdByUserId));

        Id = Guid.NewGuid();
        StudentId = studentId;
        Amount = normalizedAmount;
        CurrencyCode = currencyCode.Trim().ToUpperInvariant();
        Method = method;
        PaymentDate = paymentDate;
        CreatedByUserId = createdByUserId.Trim();
        Reference = string.IsNullOrWhiteSpace(reference) ? null : reference.Trim();
        Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        if (Reference?.Length > 80) throw new ArgumentException("Reference cannot exceed 80 characters.", nameof(reference));
        if (Notes?.Length > 500) throw new ArgumentException("Notes cannot exceed 500 characters.", nameof(notes));
        ReceiptNumber = $"REC-{paymentDate:yyyyMMdd}-{Guid.NewGuid():N}"[..25].ToUpperInvariant();
        CreatedAt = DateTimeOffset.UtcNow;
    }
}
