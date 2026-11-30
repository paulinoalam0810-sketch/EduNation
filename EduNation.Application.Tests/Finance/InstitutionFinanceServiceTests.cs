using EduNation.Application.Abstractions.Persistence;
using EduNation.Application.Exceptions;
using EduNation.Application.Finance;
using EduNation.Domain.Entities.Finance;
using Moq;

namespace EduNation.Application.Tests.Finance;

public sealed class InstitutionFinanceServiceTests
{
    [Fact]
    public async Task CreateFeeConcept_ShouldUseInstitutionCurrency()
    {
        var repository = new Mock<IFinanceRepository>();
        repository.Setup(item => item.GetSettingsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new InstitutionFinanceSettings("DOP"));
        FeeConcept? saved = null;
        repository.Setup(item => item.AddFeeConceptAsync(It.IsAny<FeeConcept>(), It.IsAny<CancellationToken>()))
            .Callback<FeeConcept, CancellationToken>((concept, _) => saved = concept)
            .Returns(Task.CompletedTask);

        var service = new InstitutionFinanceService(repository.Object);
        var result = await service.CreateFeeConceptAsync(
            new FeeConceptRequest("MENSUAL", "Mensualidad", FeeConceptCategory.Tuition, 3500m, null),
            CancellationToken.None);

        Assert.NotNull(saved);
        Assert.Equal("DOP", saved.CurrencyCode);
        Assert.Equal("DOP", result.CurrencyCode);
    }

    [Fact]
    public async Task RecordPayment_ShouldAllowPartialAllocationAndReturnImmutableReceipt()
    {
        var repository = new Mock<IFinanceRepository>();
        var studentId = Guid.NewGuid();
        var charge = CreateCharge(studentId, "DOP", 100m);
        StudentPayment? savedPayment = null;
        IReadOnlyCollection<PaymentAllocation> savedAllocations = [];

        repository.Setup(item => item.StudentExistsAsync(studentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        repository.Setup(item => item.GetChargesByIdsAsync(
                It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyCollection<Guid> ids, CancellationToken _) =>
                (IReadOnlyList<StudentCharge>)new[] { charge }.Where(item => ids.Contains(item.Id)).ToList());
        repository.Setup(item => item.AddPaymentAsync(
                It.IsAny<StudentPayment>(), It.IsAny<IReadOnlyCollection<PaymentAllocation>>(), It.IsAny<CancellationToken>()))
            .Callback<StudentPayment, IReadOnlyCollection<PaymentAllocation>, CancellationToken>((payment, allocations, _) =>
            {
                savedPayment = payment;
                savedAllocations = allocations.ToList();
            })
            .Returns(Task.CompletedTask);
        repository.Setup(item => item.GetPaymentByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => savedPayment);
        repository.Setup(item => item.GetAllocationsForPaymentsAsync(
                It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => (IReadOnlyList<PaymentAllocation>)savedAllocations.ToList());

        var service = new InstitutionFinanceService(repository.Object);
        var result = await service.RecordPaymentAsync(
            new RecordStudentPaymentRequest(
                studentId, new DateOnly(2026, 11, 30), 40m, PaymentMethod.Cash,
                [new PaymentAllocationRequest(charge.Id, 40m)], null, null),
            "cashier-user",
            CancellationToken.None);

        Assert.NotNull(savedPayment);
        Assert.Equal(40m, savedPayment.Amount);
        Assert.Equal("DOP", savedPayment.CurrencyCode);
        Assert.StartsWith("REC-20261130-", result.ReceiptNumber);
        Assert.Single(result.Allocations);
        Assert.Equal(40m, result.Allocations[0].Amount);
        Assert.Equal(60m, charge.Balance);
        Assert.Equal(StudentChargeStatus.PartiallyPaid, charge.Status);
    }

    [Fact]
    public async Task RecordPayment_ShouldRejectChargesOwnedByAnotherStudent()
    {
        var repository = new Mock<IFinanceRepository>();
        var studentId = Guid.NewGuid();
        var charge = CreateCharge(Guid.NewGuid(), "DOP", 100m);
        repository.Setup(item => item.StudentExistsAsync(studentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        repository.Setup(item => item.GetChargesByIdsAsync(
                It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { charge });

        var service = new InstitutionFinanceService(repository.Object);

        await Assert.ThrowsAsync<ConflictException>(() => service.RecordPaymentAsync(
            new RecordStudentPaymentRequest(
                studentId, new DateOnly(2026, 11, 30), 20m, PaymentMethod.Cash,
                [new PaymentAllocationRequest(charge.Id, 20m)], null, null),
            "cashier-user",
            CancellationToken.None));

        repository.Verify(item => item.AddPaymentAsync(
            It.IsAny<StudentPayment>(), It.IsAny<IReadOnlyCollection<PaymentAllocation>>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task RecordPayment_ShouldRejectMixedCurrencies()
    {
        var repository = new Mock<IFinanceRepository>();
        var studentId = Guid.NewGuid();
        var dopCharge = CreateCharge(studentId, "DOP", 100m);
        var usdCharge = CreateCharge(studentId, "USD", 100m);
        repository.Setup(item => item.StudentExistsAsync(studentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        repository.Setup(item => item.GetChargesByIdsAsync(
                It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { dopCharge, usdCharge });

        var service = new InstitutionFinanceService(repository.Object);

        await Assert.ThrowsAsync<ConflictException>(() => service.RecordPaymentAsync(
            new RecordStudentPaymentRequest(
                studentId, new DateOnly(2026, 11, 30), 50m, PaymentMethod.BankDeposit,
                [new PaymentAllocationRequest(dopCharge.Id, 25m), new PaymentAllocationRequest(usdCharge.Id, 25m)],
                "DEP-123", null),
            "cashier-user",
            CancellationToken.None));

        Assert.Equal(100m, dopCharge.Balance);
        Assert.Equal(100m, usdCharge.Balance);
        repository.Verify(item => item.AddPaymentAsync(
            It.IsAny<StudentPayment>(), It.IsAny<IReadOnlyCollection<PaymentAllocation>>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task RecordPayment_ShouldRequireExactAllocationTotal()
    {
        var repository = new Mock<IFinanceRepository>();
        var studentId = Guid.NewGuid();
        repository.Setup(item => item.StudentExistsAsync(studentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        var service = new InstitutionFinanceService(repository.Object);

        await Assert.ThrowsAsync<ArgumentException>(() => service.RecordPaymentAsync(
            new RecordStudentPaymentRequest(
                studentId, new DateOnly(2026, 11, 30), 100m, PaymentMethod.Cash,
                [new PaymentAllocationRequest(Guid.NewGuid(), 90m)], null, null),
            "cashier-user",
            CancellationToken.None));
    }

    private static StudentCharge CreateCharge(Guid studentId, string currencyCode, decimal amount)
        => new(studentId, Guid.NewGuid(), null, "Monthly tuition", amount, currencyCode,
            new DateOnly(2026, 11, 30));
}
