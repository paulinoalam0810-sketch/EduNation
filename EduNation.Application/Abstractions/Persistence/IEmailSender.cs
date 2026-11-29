namespace EduNation.Application.Abstractions.Persistence;

public interface IEmailSender
{
    Task<bool> SendAsync(string recipient, string subject, string htmlBody, CancellationToken cancellationToken);
}
