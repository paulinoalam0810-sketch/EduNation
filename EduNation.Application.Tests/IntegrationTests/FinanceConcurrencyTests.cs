using EduNation.Application.Abstractions.Tenancy;
using EduNation.Application.Exceptions;
using EduNation.Domain.Entities;
using EduNation.Domain.Entities.Finance;
using EduNation.Infrastructure.Persistence;
using EduNation.Infrastructure.Persistence.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace EduNation.Application.Tests.IntegrationTests;

public sealed class FinanceConcurrencyTests
{
    [Fact]
    public async Task ConcurrentPayments_ShouldRejectTheSecondWriteWithoutOverstatingPaidAmount()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(connection)
            .Options;
        var institutionId = Guid.NewGuid();
        Guid studentId;
        Guid chargeId;

        await using (var setup = new ApplicationDbContext(options, new DefaultTenantContext(institutionId, false)))
        {
            await setup.Database.EnsureCreatedAsync();
            setup.Institutions.Add(new Institution(institutionId, "Finance concurrency test", "FIN-CONCURRENCY"));
            await setup.SaveChangesAsync();

            var student = new Student("Ana", "Lopez", "finance-concurrency@example.test", new DateOnly(2008, 4, 12));
            var concept = new FeeConcept("TUITION", "Monthly tuition", "DOP", FeeConceptCategory.Tuition, 100m, null);
            var charge = new StudentCharge(student.Id, concept.Id, null, "Monthly tuition", 100m, "DOP",
                new DateOnly(2026, 12, 1));

            setup.AddRange(student, concept, charge);
            await setup.SaveChangesAsync();

            studentId = student.Id;
            chargeId = charge.Id;
        }

        await using var firstContext = new ApplicationDbContext(options, new DefaultTenantContext(institutionId, false));
        await using var secondContext = new ApplicationDbContext(options, new DefaultTenantContext(institutionId, false));

        var firstCharge = await firstContext.StudentCharges.SingleAsync(item => item.Id == chargeId);
        var secondCharge = await secondContext.StudentCharges.SingleAsync(item => item.Id == chargeId);
        firstCharge.ApplyPayment(60m);
        secondCharge.ApplyPayment(60m);

        var firstPayment = new StudentPayment(studentId, 60m, "DOP", PaymentMethod.Cash,
            new DateOnly(2026, 11, 30), "cashier-a", null, null);
        var secondPayment = new StudentPayment(studentId, 60m, "DOP", PaymentMethod.Cash,
            new DateOnly(2026, 11, 30), "cashier-b", null, null);

        var firstRepository = new FinanceRepository(firstContext);
        var secondRepository = new FinanceRepository(secondContext);

        await firstRepository.AddPaymentAsync(
            firstPayment,
            [new PaymentAllocation(firstPayment.Id, chargeId, 60m)],
            CancellationToken.None);

        var exception = await Assert.ThrowsAsync<ConflictException>(() => secondRepository.AddPaymentAsync(
            secondPayment,
            [new PaymentAllocation(secondPayment.Id, chargeId, 60m)],
            CancellationToken.None));

        Assert.Contains("another operation", exception.Message, StringComparison.OrdinalIgnoreCase);

        await using var verification = new ApplicationDbContext(options, new DefaultTenantContext(institutionId, false));
        var savedCharge = await verification.StudentCharges.SingleAsync(item => item.Id == chargeId);
        Assert.Equal(40m, savedCharge.Balance);
        Assert.Equal(60m, savedCharge.PaidAmount);
        Assert.Single(await verification.StudentPayments.ToListAsync());
        Assert.Single(await verification.PaymentAllocations.ToListAsync());
    }
}
