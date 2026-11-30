using EduNation.Domain.Entities.Finance;

namespace EduNation.Application.Abstractions.Persistence;

public interface IFinanceRepository
{
    Task<InstitutionFinanceSettings?> GetSettingsAsync(CancellationToken cancellationToken);
    Task SaveSettingsAsync(InstitutionFinanceSettings settings, CancellationToken cancellationToken);
    Task<IReadOnlyList<FeeConcept>> GetFeeConceptsAsync(bool includeInactive, CancellationToken cancellationToken);
    Task<FeeConcept?> GetFeeConceptByIdAsync(Guid feeConceptId, CancellationToken cancellationToken);
    Task AddFeeConceptAsync(FeeConcept concept, CancellationToken cancellationToken);
    Task SaveFeeConceptAsync(FeeConcept concept, CancellationToken cancellationToken);
    Task<bool> StudentExistsAsync(Guid studentId, CancellationToken cancellationToken);
    Task<bool> AcademicPeriodExistsAsync(Guid academicPeriodId, CancellationToken cancellationToken);
    Task AddChargeAsync(StudentCharge charge, CancellationToken cancellationToken);
    Task<StudentCharge?> GetChargeByIdAsync(Guid chargeId, CancellationToken cancellationToken);
    Task<IReadOnlyList<StudentCharge>> GetChargesByIdsAsync(IReadOnlyCollection<Guid> chargeIds, CancellationToken cancellationToken);
    Task<IReadOnlyList<StudentCharge>> GetStudentChargesAsync(Guid studentId, CancellationToken cancellationToken);
    Task AddAdjustmentAsync(StudentChargeAdjustment adjustment, CancellationToken cancellationToken);
    Task<IReadOnlyList<StudentChargeAdjustment>> GetAdjustmentsForChargesAsync(IReadOnlyCollection<Guid> chargeIds, CancellationToken cancellationToken);
    Task AddPaymentAsync(StudentPayment payment, IReadOnlyCollection<PaymentAllocation> allocations, CancellationToken cancellationToken);
    Task<StudentPayment?> GetPaymentByIdAsync(Guid paymentId, CancellationToken cancellationToken);
    Task<IReadOnlyList<StudentPayment>> GetStudentPaymentsAsync(Guid studentId, CancellationToken cancellationToken);
    Task<IReadOnlyList<PaymentAllocation>> GetAllocationsForPaymentsAsync(IReadOnlyCollection<Guid> paymentIds, CancellationToken cancellationToken);
    Task<IReadOnlyList<PaymentAllocation>> GetAllocationsForChargesAsync(IReadOnlyCollection<Guid> chargeIds, CancellationToken cancellationToken);
}
