using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using EduNation.Infrastructure.Persistence;
using EduNation.Infrastructure.Services;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EduNation.Application.Tests.Integration;

internal static class EmailOutboxTestHelper
{
    public static async Task<string> GetInvitationTokenAsync(
        IServiceProvider services, ApplicationDbContext db, string recipient)
    {
        var message = await db.EmailOutboxMessages.SingleAsync(item => item.Recipient == recipient);
        var protector = services.GetRequiredService<IDataProtectionProvider>()
            .CreateProtector(EmailOutboxProcessor.DataProtectionPurpose);
        using var payload = JsonDocument.Parse(protector.Unprotect(message.ProtectedPayload));
        var html = payload.RootElement.GetProperty("HtmlBody").GetString()
            ?? throw new InvalidOperationException("Outbox email body is missing.");
        var match = Regex.Match(html, "href=\\\"([^\\\"]+)\\\"");
        if (!match.Success) throw new InvalidOperationException("Invitation link is missing from outbox payload.");

        var link = WebUtility.HtmlDecode(match.Groups[1].Value);
        var fragment = new Uri(link).Fragment.TrimStart('#');
        var tokenPart = fragment.Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Single(part => part.StartsWith("token=", StringComparison.Ordinal));
        return Uri.UnescapeDataString(tokenPart["token=".Length..]);
    }
}