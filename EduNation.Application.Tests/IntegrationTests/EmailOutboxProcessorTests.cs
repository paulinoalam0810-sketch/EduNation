using System.Text.Json;
using EduNation.Application.Abstractions.Persistence;
using EduNation.Infrastructure.Persistence;
using EduNation.Infrastructure.Persistence.Entities;
using EduNation.Infrastructure.Services;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace EduNation.Application.Tests.Integration;

public sealed class EmailOutboxProcessorTests
{
    private static readonly Guid InstitutionId =
        Guid.Parse("00000000-0000-0000-0000-000000000001");

    [Fact]
    public async Task ProcessBatchAsync_SendsDecryptedMessageAndMarksItSent()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(connection).Options;
        var protector = new EphemeralDataProtectionProvider()
            .CreateProtector(EmailOutboxProcessor.DataProtectionPurpose);
        var sender = new FakeEmailSender(shouldSucceed: true);

        Guid messageId;
        const string secretToken = "raw-invitation-token-must-not-be-stored";
        await using (var setup = new ApplicationDbContext(options))
        {
            await setup.Database.EnsureCreatedAsync();
            var protectedPayload = protector.Protect(JsonSerializer.Serialize(new
            {
                Subject = "Invitation",
                HtmlBody = $"<a href='https://example.test/accept#{secretToken}'>Accept</a>"
            }));
            var message = new EmailOutboxMessage(
                InstitutionId, Guid.NewGuid(), "person@example.test", protectedPayload, DateTime.UtcNow, DateTime.UtcNow.AddDays(7));
            messageId = message.Id;
            setup.EmailOutboxMessages.Add(message);
            await setup.SaveChangesAsync();
            Assert.DoesNotContain(secretToken, message.ProtectedPayload);
        }

        await using (var db = new ApplicationDbContext(options))
        {
            var processor = new EmailOutboxProcessor(
                db, sender, protector, NullLogger<EmailOutboxProcessor>.Instance);

            var processed = await processor.ProcessBatchAsync(CancellationToken.None);

            Assert.Equal(1, processed);
        }

        await using var verify = new ApplicationDbContext(options);
        var persisted = await verify.EmailOutboxMessages.SingleAsync(item => item.Id == messageId);
        Assert.NotNull(persisted.SentAt);
        Assert.Equal(1, persisted.Attempts);
        Assert.Null(persisted.LeaseId);
        Assert.Null(persisted.LeaseExpiresAt);
        Assert.Equal("person@example.test", sender.Recipient);
        Assert.Equal("Invitation", sender.Subject);
        Assert.Contains(secretToken, sender.HtmlBody);
    }

    [Fact]
    public async Task ProcessBatchAsync_WhenProviderFails_SchedulesRetryAndReleasesLease()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(connection).Options;
        var protector = new EphemeralDataProtectionProvider()
            .CreateProtector(EmailOutboxProcessor.DataProtectionPurpose);
        Guid messageId;

        await using (var setup = new ApplicationDbContext(options))
        {
            await setup.Database.EnsureCreatedAsync();
            var payload = protector.Protect(JsonSerializer.Serialize(new
            {
                Subject = "Invitation",
                HtmlBody = "<p>Accept</p>"
            }));
            var message = new EmailOutboxMessage(
                InstitutionId, Guid.NewGuid(), "person@example.test", payload, DateTime.UtcNow, DateTime.UtcNow.AddDays(7));
            messageId = message.Id;
            setup.EmailOutboxMessages.Add(message);
            await setup.SaveChangesAsync();
        }

        await using (var db = new ApplicationDbContext(options))
        {
            var processor = new EmailOutboxProcessor(
                db, new FakeEmailSender(shouldSucceed: false), protector,
                NullLogger<EmailOutboxProcessor>.Instance);

            Assert.Equal(1, await processor.ProcessBatchAsync(CancellationToken.None));
        }

        await using var verify = new ApplicationDbContext(options);
        var persisted = await verify.EmailOutboxMessages.SingleAsync(item => item.Id == messageId);
        Assert.Null(persisted.SentAt);
        Assert.Null(persisted.DeadLetteredAt);
        Assert.Equal(1, persisted.Attempts);
        Assert.True(persisted.NextAttemptAt > DateTime.UtcNow);
        Assert.Null(persisted.LeaseId);
        Assert.Null(persisted.LeaseExpiresAt);
        Assert.NotNull(persisted.LastError);
    }

    [Fact]
    public async Task ProcessBatchAsync_WhenInvitationHasExpired_DeadLettersWithoutSending()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(connection).Options;
        var protector = new EphemeralDataProtectionProvider()
            .CreateProtector(EmailOutboxProcessor.DataProtectionPurpose);
        var sender = new FakeEmailSender(shouldSucceed: true);
        Guid messageId;

        await using (var setup = new ApplicationDbContext(options))
        {
            await setup.Database.EnsureCreatedAsync();
            var payload = protector.Protect(JsonSerializer.Serialize(new
            {
                Subject = "Invitation",
                HtmlBody = "<p>Expired</p>"
            }));
            var message = new EmailOutboxMessage(
                InstitutionId, Guid.NewGuid(), "expired@example.test", payload,
                DateTime.UtcNow, DateTime.UtcNow.AddDays(7));
            messageId = message.Id;
            setup.EmailOutboxMessages.Add(message);
            await setup.SaveChangesAsync();
            await setup.EmailOutboxMessages
                .Where(item => item.Id == messageId)
                .ExecuteUpdateAsync(update => update.SetProperty(
                    item => item.NotAfter, DateTime.UtcNow.AddMinutes(-1)));
        }

        await using (var db = new ApplicationDbContext(options))
        {
            var processor = new EmailOutboxProcessor(
                db, sender, protector, NullLogger<EmailOutboxProcessor>.Instance);
            Assert.Equal(0, await processor.ProcessBatchAsync(CancellationToken.None));
        }

        await using var verify = new ApplicationDbContext(options);
        var persisted = await verify.EmailOutboxMessages.SingleAsync(item => item.Id == messageId);
        Assert.Null(persisted.SentAt);
        Assert.NotNull(persisted.DeadLetteredAt);
        Assert.Contains("expired", persisted.LastError, StringComparison.OrdinalIgnoreCase);
        Assert.Null(sender.Recipient);
    }
    private sealed class FakeEmailSender(bool shouldSucceed) : IEmailSender
    {
        public string? Recipient { get; private set; }
        public string? Subject { get; private set; }
        public string? HtmlBody { get; private set; }

        public Task<bool> SendAsync(
            string recipient, string subject, string htmlBody, CancellationToken cancellationToken)
        {
            Recipient = recipient;
            Subject = subject;
            HtmlBody = htmlBody;
            return Task.FromResult(shouldSucceed);
        }
    }
}