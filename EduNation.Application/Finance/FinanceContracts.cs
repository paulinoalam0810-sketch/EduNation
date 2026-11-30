using EduNation.Domain.Entities.Finance;

namespace EduNation.Application.Finance;

public sealed record UpdateFinanceSettingsRequest(string CurrencyCode);
public sealed record FinanceSettingsResponse(string CurrencyCode, DateTimeOffset UpdatedAt);

public sealed record FeeConceptRequest(
    string Code,
    string Name,
    FeeConceptCategory Category,
    decimal? DefaultAmount,
    string? Description);

public sealed record FeeConceptResponse(
    Guid Id,
    string Code,
    string Name,
    string CurrencyCode,
    FeeConceptCategory Category,
    decimal? DefaultAmount,
    string? Description,
    bool IsActive);

public sealed record CreateStudentChargeRequest(
    Guid StudentId,
    Guid FeeConceptId,
    Guid? AcademicPeriodId,
    string? Description,
    decimal? Amount,
    DateOnly DueDate);

public sealed record StudentChargeResponse(
    Guid Id,
    Guid StudentId,
    Guid FeeConceptId,
    string FeeConceptName,
    Guid? AcademicPeriodId,
    string Description,
    string CurrencyCode,
    decimal Amount,
    decimal AdjustedAmount,
    decimal PaidAmount,
    decimal Balance,
    DateOnly DueDate,
    StudentChargeStatus Status,
    DateTimeOffset CreatedAt);

public sealed record ApplyChargeAdjustmentRequest(
    ChargeAdjustmentType Type,
    decimal Amount,
    string Reason);

public sealed record PaymentAllocationRequest(Guid ChargeId, decimal Amount);

public sealed record RecordStudentPaymentRequest(
    Guid StudentId,
    DateOnly PaymentDate,
    decimal Amount,
    PaymentMethod Method,
    IReadOnlyList<PaymentAllocationRequest> Allocations,
    string? Reference,
    string? Notes);

public sealed record PaymentAllocationResponse(
    Guid ChargeId,
    string ChargeDescription,
    decimal Amount);

public sealed record StudentPaymentResponse(
    Guid Id,
    string ReceiptNumber,
    Guid StudentId,
    DateOnly PaymentDate,
    decimal Amount,
    string CurrencyCode,
    PaymentMethod Method,
    string? Reference,
    string? Notes,
    IReadOnlyList<PaymentAllocationResponse> Allocations);

public sealed record StudentCurrencyBalanceResponse(
    string CurrencyCode,
    decimal TotalCharges,
    decimal TotalAdjustments,
    decimal TotalPaid,
    decimal OutstandingBalance);

public sealed record StudentFinancialStatementResponse(
    Guid StudentId,
    IReadOnlyList<StudentCurrencyBalanceResponse> CurrencyBalances,
    IReadOnlyList<StudentChargeResponse> Charges,
    IReadOnlyList<StudentPaymentResponse> Payments);
