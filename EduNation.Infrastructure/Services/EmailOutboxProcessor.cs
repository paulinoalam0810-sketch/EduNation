using System.Security.Cryptography;
using System.Text.Json;
using EduNation.Application.Abstractions.Persistence;
using EduNation.Infrastructure.Persistence;
using EduNation.Infrastructure.Persistence.Entities;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EduNation.Infrastructure.Services;

public sealed class EmailOutboxProcessor
{
    public const string DataProtectionPurpose = "EduNation.EmailOutbox.Payload.v1";
    private const int BatchSize = 20;
    private const int MaxAttempts = 12;
    private static int _lastCleanupDayNumber = -1;
    private readonly ApplicationDbContext _db;
    private readonly IEmailSender _emailSender;
    private readonly IDataProtector _protector;
    private readonly ILogger<EmailOutboxProcessor> _logger;

    public EmailOutboxProcessor(
        ApplicationDbContext db,
        IEmailSender emailSender,
        IDataProtector protector,
        ILogger<EmailOutboxProcessor> logger)
    {
        _db = db;
        _emailSender = emailSender;
        _protector = protector;
        _logger = logger;
    }

    public async Task<int> ProcessBatchAsync(CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        await _db.EmailOutboxMessages
            .Where(item => item.SentAt == null && item.DeadLetteredAt == null && item.NotAfter <= now)
            .ExecuteUpdateAsync(update => update
                .SetProperty(item => item.DeadLetteredAt, now)
                .SetProperty(item => item.LeaseId, (Guid?)null)
                .SetProperty(item => item.LeaseExpiresAt, (DateTime?)null)
                .SetProperty(item => item.LastError, "Invitation expired before email delivery."),
                cancellationToken);

        var cleanupDay = DateOnly.FromDateTime(now).DayNumber;
        if (Interlocked.Exchange(ref _lastCleanupDayNumber, cleanupDay) != cleanupDay)
        {
            await _db.EmailOutboxMessages
                .Where(item => item.SentAt != null && item.CreatedAt < now.AddDays(-30))
                .ExecuteDeleteAsync(cancellationToken);
            await _db.EmailOutboxMessages
                .Where(item => item.DeadLetteredAt != null && item.CreatedAt < now.AddDays(-90))
                .ExecuteDeleteAsync(cancellationToken);
        }
        var candidates = await _db.EmailOutboxMessages
            .AsNoTracking()
            .Where(item => item.SentAt == null && item.DeadLetteredAt == null
                && item.NextAttemptAt <= now && item.NotAfter > now
                && (item.LeaseExpiresAt == null || item.LeaseExpiresAt <= now))
            .OrderBy(item => item.CreatedAt)
            .Select(item => item.Id)
            .Take(BatchSize)
            .ToListAsync(cancellationToken);

        var processed = 0;
        foreach (var id in candidates)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var leaseId = Guid.NewGuid();
            var leaseUntil = DateTime.UtcNow.AddMinutes(5);
            var claimed = await _db.EmailOutboxMessages
                .Where(item => item.Id == id && item.SentAt == null && item.DeadLetteredAt == null && item.NotAfter > now
                    && item.NextAttemptAt <= now && item.NotAfter > now
                    && (item.LeaseExpiresAt == null || item.LeaseExpiresAt <= now))
                .ExecuteUpdateAsync(update => update
                    .SetProperty(item => item.LeaseId, leaseId)
                    .SetProperty(item => item.LeaseExpiresAt, leaseUntil)
                    .SetProperty(item => item.Attempts, item => item.Attempts + 1),
                    cancellationToken);
            if (claimed == 0) continue;

            var message = await _db.EmailOutboxMessages.AsNoTracking()
                .SingleOrDefaultAsync(item => item.Id == id && item.LeaseId == leaseId && item.DeadLetteredAt == null, cancellationToken);
            if (message is null) continue;

            var stillEligible = await _db.EmailOutboxMessages.AnyAsync(
                item => item.Id == id && item.LeaseId == leaseId
                    && item.DeadLetteredAt == null && item.NotAfter > DateTime.UtcNow,
                cancellationToken);
            if (!stillEligible) continue;
            var attempt = message.Attempts;
            try
            {
                var payloadJson = _protector.Unprotect(message.ProtectedPayload);
                var payload = JsonSerializer.Deserialize<EmailPayload>(payloadJson)
                    ?? throw new InvalidOperationException("Email outbox payload is empty.");

                var sent = await _emailSender.SendAsync(
                    message.Recipient, payload.Subject, payload.HtmlBody, cancellationToken);

                if (sent)
                {
                    await _db.EmailOutboxMessages
                        .Where(item => item.Id == id && item.LeaseId == leaseId)
                        .ExecuteUpdateAsync(update => update
                            .SetProperty(item => item.SentAt, DateTime.UtcNow)
                            .SetProperty(item => item.LeaseId, (Guid?)null)
                            .SetProperty(item => item.LeaseExpiresAt, (DateTime?)null)
                            .SetProperty(item => item.LastError, (string?)null),
                            cancellationToken);
                }
                else
                {
                    await ScheduleRetryAsync(id, leaseId, attempt, "Email provider did not confirm delivery.", cancellationToken);
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Email outbox message {OutboxMessageId} failed on attempt {Attempt}.", id, attempt);
                await ScheduleRetryAsync(id, leaseId, attempt, exception.GetType().Name, cancellationToken);
            }

            processed++;
        }

        return processed;
    }

    private Task<int> ScheduleRetryAsync(
        Guid id, Guid leaseId, int attempt, string error, CancellationToken cancellationToken)
    {
        var deadLetter = attempt >= MaxAttempts;
        var delayMinutes = Math.Min(360, Math.Pow(2, Math.Min(attempt - 1, 8)));
        var retryAt = DateTime.UtcNow.AddMinutes(delayMinutes);

        return _db.EmailOutboxMessages
            .Where(item => item.Id == id && item.LeaseId == leaseId)
            .ExecuteUpdateAsync(update => update
                .SetProperty(item => item.NextAttemptAt, retryAt)
                .SetProperty(item => item.DeadLetteredAt, deadLetter ? DateTime.UtcNow : null)
                .SetProperty(item => item.LeaseId, (Guid?)null)
                .SetProperty(item => item.LeaseExpiresAt, (DateTime?)null)
                .SetProperty(item => item.LastError, error.Length > 1000 ? error[..1000] : error),
                cancellationToken);
    }

    private sealed record EmailPayload(string Subject, string HtmlBody);
}