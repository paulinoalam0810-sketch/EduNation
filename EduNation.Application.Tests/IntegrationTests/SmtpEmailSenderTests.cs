using EduNation.API.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace EduNation.Application.Tests.Integration;

public sealed class SmtpEmailSenderTests
{
    [Fact]
    public async Task SendAsync_WhenDeliveryIsDisabled_DoesNotAttemptSmtpDelivery()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Email:Smtp:Enabled"] = "false",
                ["Email:Smtp:Host"] = "smtp.example.test",
                ["Email:Smtp:From"] = "noreply@example.test",
                ["Email:Smtp:Username"] = "test-user",
                ["Email:Smtp:Password"] = "test-password"
            })
            .Build();
        var sender = new SmtpEmailSender(configuration, NullLogger<SmtpEmailSender>.Instance);

        var sent = await sender.SendAsync(
            "recipient@example.test",
            "Test",
            "<p>Test</p>",
            CancellationToken.None);

        Assert.False(sent);
    }
}
