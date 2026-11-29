using System.Net;
using System.Net.Mail;
using EduNation.Application.Abstractions.Persistence;

namespace EduNation.API.Services;

public sealed class SmtpEmailSender : EduNation.Application.Abstractions.Persistence.IEmailSender
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<SmtpEmailSender> _logger;

    public SmtpEmailSender(IConfiguration configuration, ILogger<SmtpEmailSender> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<bool> SendAsync(
        string recipient, string subject, string htmlBody, CancellationToken cancellationToken)
    {
        if (!_configuration.GetValue<bool>("Email:Smtp:Enabled"))
        {
            _logger.LogDebug("Email delivery is disabled. Email was not sent.");
            return false;
        }

        var host = _configuration["Email:Smtp:Host"];
        var from = _configuration["Email:Smtp:From"];
        if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(from))
        {
            _logger.LogWarning("Email delivery is not configured. Email was not sent.");
            return false;
        }

        try
        {
            var port = int.TryParse(_configuration["Email:Smtp:Port"], out var configuredPort)
                ? configuredPort : 587;
            using var message = new MailMessage
            {
                From = new MailAddress(from, _configuration["Email:Smtp:FromName"] ?? "EduNation"),
                Subject = subject,
                Body = htmlBody,
                IsBodyHtml = true
            };
            message.To.Add(new MailAddress(recipient));

            using var client = new SmtpClient(host, port)
            {
                EnableSsl = !bool.TryParse(_configuration["Email:Smtp:EnableSsl"], out var ssl) || ssl
            };

            var username = _configuration["Email:Smtp:Username"];
            var password = _configuration["Email:Smtp:Password"];
            if (!string.IsNullOrWhiteSpace(username))
            {
                if (string.IsNullOrWhiteSpace(password))
                {
                    _logger.LogError("SMTP username is configured but its password is missing.");
                    return false;
                }
                client.Credentials = new NetworkCredential(username, password);
            }

            await client.SendMailAsync(message, cancellationToken);
            return true;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Email delivery failed.");
            return false;
        }
    }
}
