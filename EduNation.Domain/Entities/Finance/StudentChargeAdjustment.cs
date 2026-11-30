namespace EduNation.Domain.Entities.Finance;

public sealed class StudentChargeAdjustment
{
    public Guid Id { get; private set; }
    public Guid InstitutionId { get; private set; }
    public Guid StudentChargeId { get; private set; }
    public ChargeAdjustmentType Type { get; private set; }
    public decimal Amount { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public string ApprovedByUserId { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; private set; }

    private StudentChargeAdjustment() { }

    public StudentChargeAdjustment(Guid studentChargeId, ChargeAdjustmentType type, decimal amount, string reason, string approvedByUserId)
    {
        if (studentChargeId == Guid.Empty) throw new ArgumentException("Charge id is required.", nameof(studentChargeId));
        if (!Enum.IsDefined(type)) throw new ArgumentOutOfRangeException(nameof(type));
        var normalizedAmount = decimal.Round(amount, 2, MidpointRounding.AwayFromZero);
        if (normalizedAmount <= 0) throw new ArgumentOutOfRangeException(nameof(amount));
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length > 300)
            throw new ArgumentException("An adjustment reason is required and cannot exceed 300 characters.", nameof(reason));
        if (string.IsNullOrWhiteSpace(approvedByUserId))
            throw new ArgumentException("Approving user is required.", nameof(approvedByUserId));

        Id = Guid.NewGuid();
        StudentChargeId = studentChargeId;
        Type = type;
        Amount = normalizedAmount;
        Reason = reason.Trim();
        ApprovedByUserId = approvedByUserId.Trim();
        CreatedAt = DateTimeOffset.UtcNow;
    }
}
