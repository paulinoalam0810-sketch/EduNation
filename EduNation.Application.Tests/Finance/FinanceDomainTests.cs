using EduNation.Domain.Entities.Finance;

namespace EduNation.Application.Tests.Finance;

public sealed class FinanceDomainTests
{
    [Fact]
    public void InstitutionFinanceSettings_ShouldNormalizeCurrencyCode()
    {
        var settings = new InstitutionFinanceSettings("dop");

        Assert.Equal("DOP", settings.CurrencyCode);
        Assert.Throws<ArgumentException>(() => settings.UpdateCurrency("US"));
        Assert.Throws<ArgumentException>(() => settings.UpdateCurrency("U$D"));
    }

    [Fact]
    public void FeeConcept_ShouldNormalizeCodeAndRejectNegativeDefaultAmount()
    {
        var concept = new FeeConcept(" tuition ", "Monthly tuition", "dop", FeeConceptCategory.Tuition, 2500m, null);

        Assert.Equal("TUITION", concept.Code);
        Assert.Equal(2500m, concept.DefaultAmount);
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new FeeConcept("BOOK", "Books", "DOP", FeeConceptCategory.Materials, -1m, null));
    }

    [Fact]
    public void StudentCharge_ShouldSupportPartialPaymentsAndApprovedAdjustments()
    {
        var charge = CreateCharge();

        charge.ApplyPayment(30m);
        Assert.Equal(StudentChargeStatus.PartiallyPaid, charge.Status);
        Assert.Equal(70m, charge.Balance);

        charge.ApplyAdjustment(20m);
        Assert.Equal(50m, charge.Balance);

        charge.ApplyPayment(50m);
        Assert.Equal(StudentChargeStatus.Paid, charge.Status);
        Assert.Equal(80m, charge.PaidAmount);
        Assert.Equal(20m, charge.AdjustedAmount);
        Assert.Equal(0m, charge.Balance);
    }

    [Fact]
    public void StudentCharge_ShouldBecomeWaivedWhenFullyExemptedBeforePayment()
    {
        var charge = CreateCharge();

        charge.ApplyAdjustment(100m);

        Assert.Equal(StudentChargeStatus.Waived, charge.Status);
        Assert.Equal(0m, charge.PaidAmount);
        Assert.Equal(0m, charge.Balance);
    }

    [Fact]
    public void StudentCharge_ShouldRejectAdjustmentOrPaymentAboveOutstandingBalance()
    {
        var charge = CreateCharge();

        Assert.Throws<InvalidOperationException>(() => charge.ApplyAdjustment(101m));
        Assert.Throws<InvalidOperationException>(() => charge.ApplyPayment(101m));
        Assert.Throws<ArgumentOutOfRangeException>(() => charge.ApplyPayment(0m));
    }

    [Fact]
    public void StudentPayment_ShouldCreateImmutableCompletedReceiptWithPermittedMethod()
    {
        var payment = new StudentPayment(
            Guid.NewGuid(), 500m, "DOP", PaymentMethod.Cash,
            new DateOnly(2026, 11, 30), "cashier-user", null, "Payment at cashier");

        Assert.StartsWith("REC-20261130-", payment.ReceiptNumber);
        Assert.Equal(500m, payment.Amount);
        Assert.Equal(PaymentMethod.Cash, payment.Method);
        Assert.Equal("DOP", payment.CurrencyCode);
        Assert.Equal(2, Enum.GetValues<PaymentMethod>().Length);
        Assert.Contains(PaymentMethod.BankDeposit, Enum.GetValues<PaymentMethod>());
    }

    [Fact]
    public void StudentPayment_ShouldRejectUnsupportedMethodAndNonPositiveAmount()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new StudentPayment(
            Guid.NewGuid(), 0m, "DOP", PaymentMethod.Cash,
            new DateOnly(2026, 11, 30), "cashier-user", null, null));

        Assert.Throws<ArgumentOutOfRangeException>(() => new StudentPayment(
            Guid.NewGuid(), 100m, "DOP", (PaymentMethod)99,
            new DateOnly(2026, 11, 30), "cashier-user", null, null));
    }

    private static StudentCharge CreateCharge() => new(
        Guid.NewGuid(),
        Guid.NewGuid(),
        null,
        "Monthly tuition - November",
        100m,
        "DOP",
        new DateOnly(2026, 11, 30));
}
