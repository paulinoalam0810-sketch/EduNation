using EduNation.Application.Abstractions.Persistence;
using EduNation.Application.Exceptions;
using EduNation.Domain.Entities.Finance;
using Microsoft.EntityFrameworkCore;

namespace EduNation.Infrastructure.Persistence.Repositories;

public sealed class FinanceRepository : IFinanceRepository
{
    private readonly ApplicationDbContext _db;

    public FinanceRepository(ApplicationDbContext db) => _db = db;

    public Task<InstitutionFinanceSettings?> GetSettingsAsync(CancellationToken cancellationToken)
        => _db.FinanceSettings.SingleOrDefaultAsync(cancellationToken);

    public async Task SaveSettingsAsync(InstitutionFinanceSettings settings, CancellationToken cancellationToken)
    {
        if (_db.Entry(settings).State == EntityState.Detached)
            _db.FinanceSettings.Add(settings);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<FeeConcept>> GetFeeConceptsAsync(bool includeInactive, CancellationToken cancellationToken)
        => await _db.FeeConcepts.AsNoTracking()
            .Where(item => includeInactive || item.IsActive)
            .OrderBy(item => item.Name)
            .ToListAsync(cancellationToken);

    public Task<FeeConcept?> GetFeeConceptByIdAsync(Guid feeConceptId, CancellationToken cancellationToken)
        => _db.FeeConcepts.SingleOrDefaultAsync(item => item.Id == feeConceptId, cancellationToken);

    public async Task AddFeeConceptAsync(FeeConcept concept, CancellationToken cancellationToken)
    {
        _db.FeeConcepts.Add(concept);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public Task SaveFeeConceptAsync(FeeConcept concept, CancellationToken cancellationToken)
        => _db.SaveChangesAsync(cancellationToken);

    public Task<bool> StudentExistsAsync(Guid studentId, CancellationToken cancellationToken)
        => _db.Students.AnyAsync(item => item.Id == studentId && item.IsActive, cancellationToken);

    public Task<bool> AcademicPeriodExistsAsync(Guid academicPeriodId, CancellationToken cancellationToken)
        => _db.AcademicPeriods.AnyAsync(item => item.Id == academicPeriodId && item.IsActive, cancellationToken);

    public async Task AddChargeAsync(StudentCharge charge, CancellationToken cancellationToken)
    {
        _db.StudentCharges.Add(charge);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public Task<StudentCharge?> GetChargeByIdAsync(Guid chargeId, CancellationToken cancellationToken)
        => _db.StudentCharges.SingleOrDefaultAsync(item => item.Id == chargeId, cancellationToken);

    public async Task<IReadOnlyList<StudentCharge>> GetChargesByIdsAsync(
        IReadOnlyCollection<Guid> chargeIds, CancellationToken cancellationToken)
    {
        if (chargeIds.Count == 0) return [];
        return await _db.StudentCharges
            .Where(item => chargeIds.Contains(item.Id))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<StudentCharge>> GetStudentChargesAsync(Guid studentId, CancellationToken cancellationToken)
        => await _db.StudentCharges.AsNoTracking()
            .Where(item => item.StudentId == studentId)
            .OrderByDescending(item => item.DueDate)
            .ThenBy(item => item.Id)
            .ToListAsync(cancellationToken);

    public async Task AddAdjustmentAsync(StudentChargeAdjustment adjustment, CancellationToken cancellationToken)
    {
        _db.StudentChargeAdjustments.Add(adjustment);
        await SaveFinancialMutationAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<StudentChargeAdjustment>> GetAdjustmentsForChargesAsync(
        IReadOnlyCollection<Guid> chargeIds, CancellationToken cancellationToken)
    {
        if (chargeIds.Count == 0) return [];
        return await _db.StudentChargeAdjustments.AsNoTracking()
            .Where(item => chargeIds.Contains(item.StudentChargeId))
            .OrderBy(item => item.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task AddPaymentAsync(
        StudentPayment payment,
        IReadOnlyCollection<PaymentAllocation> allocations,
        CancellationToken cancellationToken)
    {
        _db.StudentPayments.Add(payment);
        _db.PaymentAllocations.AddRange(allocations);
        await SaveFinancialMutationAsync(cancellationToken);
    }

    public Task<StudentPayment?> GetPaymentByIdAsync(Guid paymentId, CancellationToken cancellationToken)
        => _db.StudentPayments.AsNoTracking().SingleOrDefaultAsync(item => item.Id == paymentId, cancellationToken);

    public async Task<IReadOnlyList<StudentPayment>> GetStudentPaymentsAsync(Guid studentId, CancellationToken cancellationToken)
        => await _db.StudentPayments.AsNoTracking()
            .Where(item => item.StudentId == studentId)
            .OrderByDescending(item => item.PaymentDate)
            .ThenBy(item => item.Id)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<PaymentAllocation>> GetAllocationsForPaymentsAsync(
        IReadOnlyCollection<Guid> paymentIds, CancellationToken cancellationToken)
    {
        if (paymentIds.Count == 0) return [];
        return await _db.PaymentAllocations.AsNoTracking()
            .Where(item => paymentIds.Contains(item.StudentPaymentId))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<PaymentAllocation>> GetAllocationsForChargesAsync(
        IReadOnlyCollection<Guid> chargeIds, CancellationToken cancellationToken)
    {
        if (chargeIds.Count == 0) return [];
        return await _db.PaymentAllocations.AsNoTracking()
            .Where(item => chargeIds.Contains(item.StudentChargeId))
            .ToListAsync(cancellationToken);
    }

    private async Task SaveFinancialMutationAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException("The charge was changed by another operation. Reload the statement and retry.");
        }
    }
}
