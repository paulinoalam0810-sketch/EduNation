namespace EduNation.Domain.Entities.Finance;

public sealed class PaymentAllocation
{
    public Guid Id { get; private set; }
    public Guid InstitutionId { get; private set; }
    public Guid StudentPaymentId { get; private set; }
    public Guid StudentChargeId { get; private set; }
    public decimal Amount { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    private PaymentAllocation() { }

    public PaymentAllocation(Guid studentPaymentId, Guid studentChargeId, decimal amount)
    {
        if (studentPaymentId == Guid.Empty) throw new ArgumentException("Payment id is required.", nameof(studentPaymentId));
        if (studentChargeId == Guid.Empty) throw new ArgumentException("Charge id is required.", nameof(studentChargeId));
        var normalizedAmount = decimal.Round(amount, 2, MidpointRounding.AwayFromZero);
        if (normalizedAmount <= 0) throw new ArgumentOutOfRangeException(nameof(amount));

        Id = Guid.NewGuid();
        StudentPaymentId = studentPaymentId;
        StudentChargeId = studentChargeId;
        Amount = normalizedAmount;
        CreatedAt = DateTimeOffset.UtcNow;
    }
}
