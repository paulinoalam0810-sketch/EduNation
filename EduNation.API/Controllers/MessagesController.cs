using System.Security.Claims;
using EduNation.API.Security;
using EduNation.Application.Abstractions.Persistence;
using EduNation.Application.Messaging;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EduNation.API.Controllers;

[ApiController]
[Route("api/messages")]
[Authorize]
public sealed class MessagesController : ControllerBase
{
    private readonly IInstitutionMessagingService _messaging;

    public MessagesController(IInstitutionMessagingService messaging) => _messaging = messaging;

    [HttpGet]
    [Authorize(Policy = "Permission:messages.read")]
    public async Task<IActionResult> GetInbox(CancellationToken cancellationToken)
        => Ok(await _messaging.GetInboxAsync(cancellationToken));

    [HttpGet("recipients")]
    [Authorize(Policy = "Permission:messages.send")]
    public async Task<IActionResult> GetRecipients([FromQuery] string? search, CancellationToken cancellationToken)
        => Ok(await _messaging.GetRecipientsAsync(search, cancellationToken));

    [HttpGet("{conversationId:guid}")]
    [Authorize(Policy = "Permission:messages.read")]
    public async Task<IActionResult> GetConversation(Guid conversationId, CancellationToken cancellationToken)
    {
        var conversation = await _messaging.GetConversationAsync(conversationId, cancellationToken);
        return conversation is null ? NotFound() : Ok(conversation);
    }

    [HttpPost]
    [Authorize(Policy = "Permission:messages.send")]
    public async Task<IActionResult> CreateConversation([FromBody] CreateConversationRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var conversation = await _messaging.CreateConversationAsync(request, cancellationToken);
            return CreatedAtAction(nameof(GetConversation), new { conversationId = conversation.Id }, conversation);
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new ProblemDetails { Title = "Solicitud no válida", Detail = exception.Message, Status = StatusCodes.Status400BadRequest });
        }
    }

    [HttpPost("{conversationId:guid}/messages")]
    [Authorize(Policy = "Permission:messages.send")]
    public async Task<IActionResult> SendMessage(Guid conversationId, [FromBody] SendMessageRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var message = await _messaging.SendMessageAsync(conversationId, request.Body, cancellationToken);
            return message is null ? NotFound() : Ok(message);
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new ProblemDetails { Title = "Mensaje no válido", Detail = exception.Message, Status = StatusCodes.Status400BadRequest });
        }
    }

    [HttpPost("{conversationId:guid}/read")]
    [Authorize(Policy = "Permission:messages.read")]
    public async Task<IActionResult> MarkRead(Guid conversationId, CancellationToken cancellationToken)
        => await _messaging.MarkConversationReadAsync(conversationId, cancellationToken) ? NoContent() : NotFound();
}
