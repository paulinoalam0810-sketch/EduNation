using EduNation.Application.Abstractions.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EduNation.API.Controllers;

[ApiController]
[Route("api/notifications")]
[Authorize]
public sealed class NotificationsController : ControllerBase
{
    private readonly IInstitutionNotificationService _notifications;

    public NotificationsController(IInstitutionNotificationService notifications)
        => _notifications = notifications;

    [HttpGet]
    public async Task<IActionResult> GetMine(
        [FromQuery] int take = 20,
        [FromQuery] bool unreadOnly = false,
        CancellationToken cancellationToken = default)
        => Ok(await _notifications.GetMineAsync(take, unreadOnly, cancellationToken));

    [HttpGet("unread-count")]
    public async Task<IActionResult> GetUnreadCount(CancellationToken cancellationToken)
        => Ok(new { count = await _notifications.GetUnreadCountAsync(cancellationToken) });

    [HttpPost("{notificationId:guid}/read")]
    public async Task<IActionResult> MarkRead(Guid notificationId, CancellationToken cancellationToken)
    {
        var updated = await _notifications.MarkReadAsync(notificationId, cancellationToken);
        return updated ? NoContent() : NotFound();
    }

    [HttpPost("read-all")]
    public async Task<IActionResult> MarkAllRead(CancellationToken cancellationToken)
        => Ok(new { updatedCount = await _notifications.MarkAllReadAsync(cancellationToken) });
}
