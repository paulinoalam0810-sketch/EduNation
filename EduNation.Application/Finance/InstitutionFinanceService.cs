using EduNation.Application.Abstractions.Persistence;
using EduNation.Application.Exceptions;
using EduNation.Domain.Entities.Finance;

namespace EduNation.Application.Finance;

public sealed class InstitutionFinanceService
{
    private readonly IFinanceRepository _repository;

    public InstitutionFinanceService(IFinanceRepository repository) => _repository = repository;

    public async Task<FinanceSettingsResponse?> GetSettingsAsync(CancellationToken cancellationToken)
    {
        var settings = await _repository.GetSettingsAsync(cancellationToken);
        return settings is null ? null : new FinanceSettingsResponse(settings.CurrencyCode, settings.UpdatedAt);
    }

    public async Task<FinanceSettingsResponse> UpdateSettingsAsync(
        UpdateFinanceSettingsRequest request, CancellationToken cancellationToken)
    {
        var settings = await _repository.GetSettingsAsync(cancellationToken);
        if (settings is null)
            settings = new InstitutionFinanceSettings(request.CurrencyCode);
        else
            settings.UpdateCurrency(request.CurrencyCode);

        await _repository.SaveSettingsAsync(settings, cancellationToken);
        return new FinanceSettingsResponse(settings.CurrencyCode, settings.UpdatedAt);
    }

    public async Task<IReadOnlyList<FeeConceptResponse>> GetFeeConceptsAsync(
        bool includeInactive, CancellationToken cancellationToken)
    {
        var concepts = await _repository.GetFeeConceptsAsync(includeInactive, cancellationToken);
        return concepts.Select(MapFeeConcept).ToList();
    }

    public async Task<FeeConceptResponse> CreateFeeConceptAsync(
        FeeConceptRequest request, CancellationToken cancellationToken)
    {
        var settings = await RequireSettingsAsync(cancellationToken);
        var concept = new FeeConcept(
            request.Code, request.Name, settings.CurrencyCode, request.Category,
            request.DefaultAmount, request.Description);
        await _repository.AddFeeConceptAsync(concept, cancellationToken);
        return MapFeeConcept(concept);
    }

    public async Task<FeeConceptResponse> UpdateFeeConceptAsync(
        Guid feeConceptId, FeeConceptRequest request, CancellationToken cancellationToken)
    {
        var settings = await RequireSettingsAsync(cancellationToken);
        var concept = await _repository.GetFeeConceptByIdAsync(feeConceptId, cancellationToken)
            ?? throw new NotFoundException("Fee concept was not found.");
        concept.Update(
            request.Code, request.Name, settings.CurrencyCode, request.Category,
            request.DefaultAmount, request.Description);
        await _repository.SaveFeeConceptAsync(concept, cancellationToken);
        return MapFeeConcept(concept);
    }

    public async Task DeactivateFeeConceptAsync(Guid feeConceptId, CancellationToken cancellationToken)
    {
        var concept = await _repository.GetFeeConceptByIdAsync(feeConceptId, cancellationToken)
            ?? throw new NotFoundException("Fee concept was not found.");
        concept.Deactivate();
        await _repository.SaveFeeConceptAsync(concept, cancellationToken);
    }

    public async Task<StudentChargeResponse> CreateChargeAsync(
        CreateStudentChargeRequest request, CancellationToken cancellationToken)
    {
        var settings = await RequireSettingsAsync(cancellationToken);
        if (!await _repository.StudentExistsAsync(request.StudentId, cancellationToken))
            throw new NotFoundException("Active student was not found.");

        var concept = await _repository.GetFeeConceptByIdAsync(request.FeeConceptId, cancellationToken)
            ?? throw new NotFoundException("Fee concept was not found.");
        if (!concept.IsActive)
            throw new ConflictException("Inactive fee concepts cannot be used to create charges.");
        if (!string.Equals(concept.CurrencyCode, settings.CurrencyCode, StringComparison.Ordinal))
            throw new ConflictException("Update this fee concept to the institution's current currency before creating new charges.");

        if (request.AcademicPeriodId.HasValue
            && !await _repository.AcademicPeriodExistsAsync(request.AcademicPeriodId.Value, cancellationToken))
            throw new NotFoundException("Active academic period was not found.");

        var amount = request.Amount ?? concept.DefaultAmount
            ?? throw new ArgumentException("A charge amount is required because the fee concept has no default amount.", nameof(request));
        var description = string.IsNullOrWhiteSpace(request.Description) ? concept.Name : request.Description;
        var charge = new StudentCharge(
            request.StudentId, request.FeeConceptId, request.AcademicPeriodId,
            description, amount, settings.CurrencyCode, request.DueDate);

        await _repository.AddChargeAsync(charge, cancellationToken);
        return MapCharge(charge, concept.Name);
    }

    public async Task<IReadOnlyList<StudentChargeResponse>> GetStudentChargesAsync(
        Guid studentId, CancellationToken cancellationToken)
    {
        if (!await _repository.StudentExistsAsync(studentId, cancellationToken))
            throw new NotFoundException("Active student was not found.");

        var charges = await _repository.GetStudentChargesAsync(studentId, cancellationToken);
        var concepts = await _repository.GetFeeConceptsAsync(includeInactive: true, cancellationToken);
        var conceptsById = concepts.ToDictionary(item => item.Id);
        return charges.Select(charge => MapCharge(
            charge, conceptsById.GetValueOrDefault(charge.FeeConceptId)?.Name ?? "Concepto inactivo")).ToList();
    }

    public async Task ApplyAdjustmentAsync(
        Guid chargeId,
        ApplyChargeAdjustmentRequest request,
        string approvedByUserId,
        CancellationToken cancellationToken)
    {
        var charge = await _repository.GetChargeByIdAsync(chargeId, cancellationToken)
            ?? throw new NotFoundException("Student charge was not found.");
        var adjustment = new StudentChargeAdjustment(
            charge.Id, request.Type, request.Amount, request.Reason, approvedByUserId);
        try
        {
            charge.ApplyAdjustment(request.Amount);
        }
        catch (InvalidOperationException exception)
        {
            throw new ConflictException(exception.Message);
        }
        await _repository.AddAdjustmentAsync(adjustment, cancellationToken);
    }

    public async Task<StudentPaymentResponse> RecordPaymentAsync(
        RecordStudentPaymentRequest request,
        string createdByUserId,
        CancellationToken cancellationToken)
    {
        if (!await _repository.StudentExistsAsync(request.StudentId, cancellationToken))
            throw new NotFoundException("Active student was not found.");
        if (request.Allocations is null || request.Allocations.Count == 0)
            throw new ArgumentException("At least one charge allocation is required.", nameof(request));
        if (request.Allocations.Any(item => item.ChargeId == Guid.Empty || item.Amount <= 0))
            throw new ArgumentException("Every allocation must contain a charge and an amount greater than zero.", nameof(request));

        var duplicateCharge = request.Allocations.GroupBy(item => item.ChargeId).Any(group => group.Count() > 1);
        if (duplicateCharge)
            throw new ArgumentException("A charge can only appear once in a payment.", nameof(request));

        var roundedAmount = decimal.Round(request.Amount, 2, MidpointRounding.AwayFromZero);
        var roundedAllocationTotal = request.Allocations.Sum(item =>
            decimal.Round(item.Amount, 2, MidpointRounding.AwayFromZero));
        if (roundedAmount <= 0 || roundedAllocationTotal != roundedAmount)
            throw new ArgumentException("Payment amount must equal the sum of its allocations.", nameof(request));

        var chargeIds = request.Allocations.Select(item => item.ChargeId).ToArray();
        var charges = await _repository.GetChargesByIdsAsync(chargeIds, cancellationToken);
        if (charges.Count != chargeIds.Length)
            throw new NotFoundException("One or more student charges were not found.");

        if (charges.Any(charge => charge.StudentId != request.StudentId))
            throw new ConflictException("A payment can only be applied to charges belonging to the selected student.");

        var currencies = charges.Select(charge => charge.CurrencyCode).Distinct(StringComparer.Ordinal).ToArray();
        if (currencies.Length != 1)
            throw new ConflictException("A single payment cannot combine charges in different currencies.");

        var payment = new StudentPayment(
            request.StudentId, roundedAmount, currencies[0], request.Method,
            request.PaymentDate, createdByUserId, request.Reference, request.Notes);
        var paymentAllocations = request.Allocations.Select(item =>
            new PaymentAllocation(payment.Id, item.ChargeId,
                decimal.Round(item.Amount, 2, MidpointRounding.AwayFromZero))).ToList();
        var chargesById = charges.ToDictionary(item => item.Id);
        try
        {
            foreach (var allocation in request.Allocations)
            {
                chargesById[allocation.ChargeId].ApplyPayment(
                    decimal.Round(allocation.Amount, 2, MidpointRounding.AwayFromZero));
            }
        }
        catch (InvalidOperationException exception)
        {
            throw new ConflictException(exception.Message);
        }

        await _repository.AddPaymentAsync(payment, paymentAllocations, cancellationToken);
        return await GetPaymentReceiptAsync(payment.Id, cancellationToken);
    }

    public async Task<StudentPaymentResponse> GetPaymentReceiptAsync(
        Guid paymentId, CancellationToken cancellationToken)
    {
        var payment = await _repository.GetPaymentByIdAsync(paymentId, cancellationToken)
            ?? throw new NotFoundException("Payment receipt was not found.");
        var allocations = await _repository.GetAllocationsForPaymentsAsync([payment.Id], cancellationToken);
        var charges = await _repository.GetChargesByIdsAsync(
            allocations.Select(item => item.StudentChargeId).ToArray(), cancellationToken);
        var chargesById = charges.ToDictionary(item => item.Id);

        return new StudentPaymentResponse(
            payment.Id,
            payment.ReceiptNumber,
            payment.StudentId,
            payment.PaymentDate,
            payment.Amount,
            payment.CurrencyCode,
            payment.Method,
            payment.Reference,
            payment.Notes,
            allocations.Select(item => new PaymentAllocationResponse(
                item.StudentChargeId,
                chargesById.GetValueOrDefault(item.StudentChargeId)?.Description ?? "Cargo",
                item.Amount)).ToList());
    }

    public async Task<StudentFinancialStatementResponse> GetStudentStatementAsync(
        Guid studentId, CancellationToken cancellationToken)
    {
        if (!await _repository.StudentExistsAsync(studentId, cancellationToken))
            throw new NotFoundException("Active student was not found.");

        var charges = await _repository.GetStudentChargesAsync(studentId, cancellationToken);
        var payments = await _repository.GetStudentPaymentsAsync(studentId, cancellationToken);
        var chargeIds = charges.Select(item => item.Id).ToArray();
        var paymentIds = payments.Select(item => item.Id).ToArray();
        var adjustments = await _repository.GetAdjustmentsForChargesAsync(chargeIds, cancellationToken);
        var allocations = await _repository.GetAllocationsForPaymentsAsync(paymentIds, cancellationToken);
        var concepts = await _repository.GetFeeConceptsAsync(includeInactive: true, cancellationToken);
        var conceptsById = concepts.ToDictionary(item => item.Id);
        var chargesById = charges.ToDictionary(item => item.Id);

        var chargeResponses = charges.Select(charge => MapCharge(
            charge, conceptsById.GetValueOrDefault(charge.FeeConceptId)?.Name ?? "Concepto inactivo")).ToList();

        var paymentResponses = payments.Select(payment => MapPayment(
            payment,
            allocations.Where(item => item.StudentPaymentId == payment.Id),
            chargesById)).ToList();

        var adjustmentTotals = adjustments.GroupBy(item => item.StudentChargeId)
            .ToDictionary(group => group.Key, group => group.Sum(item => item.Amount));

        var balances = charges.GroupBy(item => item.CurrencyCode, StringComparer.Ordinal)
            .Select(group =>
            {
                var groupCharges = group.ToList();
                return new StudentCurrencyBalanceResponse(
                    group.Key,
                    groupCharges.Sum(item => item.Amount),
                    groupCharges.Sum(item => adjustmentTotals.GetValueOrDefault(item.Id)),
                    groupCharges.Sum(item => item.PaidAmount),
                    groupCharges.Sum(item => item.Balance));
            })
            .OrderBy(item => item.CurrencyCode)
            .ToList();

        return new StudentFinancialStatementResponse(studentId, balances, chargeResponses, paymentResponses);
    }

    private async Task<InstitutionFinanceSettings> RequireSettingsAsync(CancellationToken cancellationToken)
        => await _repository.GetSettingsAsync(cancellationToken)
            ?? throw new ConflictException("Configure the institution's principal currency before using the finance module.");

    private static FeeConceptResponse MapFeeConcept(FeeConcept concept)
        => new(concept.Id, concept.Code, concept.Name, concept.CurrencyCode,
            concept.Category, concept.DefaultAmount, concept.Description, concept.IsActive);

    private static StudentChargeResponse MapCharge(StudentCharge charge, string feeConceptName)
        => new(charge.Id, charge.StudentId, charge.FeeConceptId, feeConceptName,
            charge.AcademicPeriodId, charge.Description, charge.CurrencyCode,
            charge.Amount, charge.AdjustedAmount, charge.PaidAmount, charge.Balance,
            charge.DueDate, charge.Status, charge.CreatedAt);

    private static StudentPaymentResponse MapPayment(
        StudentPayment payment,
        IEnumerable<PaymentAllocation> allocations,
        IReadOnlyDictionary<Guid, StudentCharge> chargesById)
        => new(payment.Id, payment.ReceiptNumber, payment.StudentId, payment.PaymentDate,
            payment.Amount, payment.CurrencyCode, payment.Method, payment.Reference, payment.Notes,
            allocations.Select(item => new PaymentAllocationResponse(
                item.StudentChargeId,
                chargesById.GetValueOrDefault(item.StudentChargeId)?.Description ?? "Cargo",
                item.Amount)).ToList());
}
