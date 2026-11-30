using System.Security.Claims;
using EduNation.Application.Abstractions.Persistence;
using EduNation.Application.Finance;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EduNation.API.Controllers;

[ApiController]
[Route("api/finance")]
[Authorize]
public sealed class FinanceController : ControllerBase
{
    private readonly InstitutionFinanceService _finance;
    private readonly IInstitutionNotificationService _notifications;
    private readonly ILogger<FinanceController> _logger;

    public FinanceController(
        InstitutionFinanceService finance,
        IInstitutionNotificationService notifications,
        ILogger<FinanceController> logger)
    {
        _finance = finance;
        _notifications = notifications;
        _logger = logger;
    }

    [HttpGet("settings")]
    [Authorize(Policy = "Permission:finance.read")]
    public async Task<IActionResult> GetSettings(CancellationToken cancellationToken)
    {
        var settings = await _finance.GetSettingsAsync(cancellationToken);
        return new JsonResult(settings) { StatusCode = StatusCodes.Status200OK };
    }

    [HttpPut("settings")]
    [Authorize(Policy = "Permission:finance.settings.manage")]
    public async Task<IActionResult> UpdateSettings(
        UpdateFinanceSettingsRequest request, CancellationToken cancellationToken)
        => Ok(await _finance.UpdateSettingsAsync(request, cancellationToken));

    [HttpGet("fee-concepts")]
    [Authorize(Policy = "Permission:finance.read")]
    public async Task<IActionResult> GetFeeConcepts(
        [FromQuery] bool includeInactive, CancellationToken cancellationToken)
        => Ok(await _finance.GetFeeConceptsAsync(includeInactive, cancellationToken));

    [HttpPost("fee-concepts")]
    [Authorize(Policy = "Permission:finance.charges.manage")]
    public async Task<IActionResult> CreateFeeConcept(
        FeeConceptRequest request, CancellationToken cancellationToken)
    {
        var result = await _finance.CreateFeeConceptAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, result);
    }

    [HttpPut("fee-concepts/{feeConceptId:guid}")]
    [Authorize(Policy = "Permission:finance.charges.manage")]
    public async Task<IActionResult> UpdateFeeConcept(
        Guid feeConceptId, FeeConceptRequest request, CancellationToken cancellationToken)
        => Ok(await _finance.UpdateFeeConceptAsync(feeConceptId, request, cancellationToken));

    [HttpDelete("fee-concepts/{feeConceptId:guid}")]
    [Authorize(Policy = "Permission:finance.charges.manage")]
    public async Task<IActionResult> DeactivateFeeConcept(
        Guid feeConceptId, CancellationToken cancellationToken)
    {
        await _finance.DeactivateFeeConceptAsync(feeConceptId, cancellationToken);
        return NoContent();
    }

    [HttpPost("charges")]
    [Authorize(Policy = "Permission:finance.charges.manage")]
    public async Task<IActionResult> CreateCharge(
        CreateStudentChargeRequest request, CancellationToken cancellationToken)
    {
        var result = await _finance.CreateChargeAsync(request, cancellationToken);
        try
        {
            await _notifications.NotifyChargeCreatedAsync(result.Id, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger.LogError(exception,
                "Charge {ChargeId} was created, but its notifications could not be dispatched.", result.Id);
        }
        return CreatedAtAction(nameof(GetStudentCharges), new { studentId = result.StudentId }, result);
    }

    [HttpGet("students/{studentId:guid}/charges")]
    [Authorize(Policy = "Permission:finance.read")]
    public async Task<IActionResult> GetStudentCharges(Guid studentId, CancellationToken cancellationToken)
        => Ok(await _finance.GetStudentChargesAsync(studentId, cancellationToken));

    [HttpPost("charges/{chargeId:guid}/adjustments")]
    [Authorize(Policy = "Permission:finance.adjustments.approve")]
    public async Task<IActionResult> ApplyAdjustment(
        Guid chargeId, ApplyChargeAdjustmentRequest request, CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return Unauthorized();
        await _finance.ApplyAdjustmentAsync(chargeId, request, userId, cancellationToken);
        return NoContent();
    }

    [HttpPost("payments")]
    [Authorize(Policy = "Permission:finance.payments.record")]
    public async Task<IActionResult> RecordPayment(
        RecordStudentPaymentRequest request, CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return Unauthorized();
        var result = await _finance.RecordPaymentAsync(request, userId, cancellationToken);
        try
        {
            await _notifications.NotifyPaymentRecordedAsync(result.Id, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger.LogError(exception,
                "Payment {PaymentId} was recorded, but its notifications could not be dispatched.", result.Id);
        }
        return CreatedAtAction(nameof(GetPaymentReceipt), new { paymentId = result.Id }, result);
    }

    [HttpGet("payments/{paymentId:guid}/receipt")]
    [Authorize(Policy = "Permission:finance.read")]
    public async Task<IActionResult> GetPaymentReceipt(Guid paymentId, CancellationToken cancellationToken)
        => Ok(await _finance.GetPaymentReceiptAsync(paymentId, cancellationToken));

    [HttpGet("students/{studentId:guid}/statement")]
    [Authorize(Policy = "Permission:finance.read")]
    public async Task<IActionResult> GetStudentStatement(Guid studentId, CancellationToken cancellationToken)
        => Ok(await _finance.GetStudentStatementAsync(studentId, cancellationToken));
}
