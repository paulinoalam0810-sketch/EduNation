using EduNation.Application.Abstractions.Persistence;
using EduNation.Application.Abstractions.Tenancy;
using EduNation.Application.Messaging;
using EduNation.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EduNation.Infrastructure.Persistence.Repositories;

public sealed class InstitutionMessagingService : IInstitutionMessagingService
{
    private readonly ApplicationDbContext _db;
    private readonly ITenantContext _tenant;

    public InstitutionMessagingService(ApplicationDbContext db, ITenantContext tenant)
    {
        _db = db;
        _tenant = tenant;
    }

    private string CurrentUserId => _tenant.UserId ?? throw new UnauthorizedAccessException();
    private Guid InstitutionId => _tenant.InstitutionId is Guid id && id != Guid.Empty ? id : throw new UnauthorizedAccessException();

    public async Task<IReadOnlyList<ConversationSummaryResponse>> GetInboxAsync(CancellationToken cancellationToken)
    {
        var userId = CurrentUserId;
        var participantRows = await _db.InstitutionConversationParticipants.AsNoTracking()
            .Where(item => item.UserId == userId)
            .ToListAsync(cancellationToken);
        var readAt = participantRows.ToDictionary(item => item.ConversationId, item => item.LastReadAt);
        var ids = readAt.Keys.ToList();
        if (ids.Count == 0) return [];

        var conversations = await _db.InstitutionConversations.AsNoTracking()
            .Where(item => ids.Contains(item.Id))
            .OrderByDescending(item => item.LastMessageAt)
            .Take(100)
            .ToListAsync(cancellationToken);

        var result = new List<ConversationSummaryResponse>(conversations.Count);
        foreach (var conversation in conversations)
        {
            var participants = await GetParticipantsAsync(conversation.Id, cancellationToken);
            var lastMessageEntity = await _db.InstitutionMessages.AsNoTracking()
                .Where(item => item.ConversationId == conversation.Id)
                .OrderByDescending(item => item.SentAt)
                .FirstOrDefaultAsync(cancellationToken);
            var lastReadAt = readAt[conversation.Id] ?? DateTimeOffset.MinValue;
            var unread = await _db.InstitutionMessages.AsNoTracking()
                .CountAsync(item => item.ConversationId == conversation.Id
                    && item.SenderUserId != userId
                    && item.SentAt > lastReadAt, cancellationToken);
            result.Add(new ConversationSummaryResponse(
                conversation.Id, conversation.Subject, conversation.CreatedByUserId,
                conversation.CreatedAt, conversation.LastMessageAt, unread, participants,
                lastMessageEntity is null ? null : await MapMessageAsync(lastMessageEntity, cancellationToken)));
        }
        return result;
    }

    public async Task<ConversationDetailResponse?> GetConversationAsync(Guid conversationId, CancellationToken cancellationToken)
    {
        if (conversationId == Guid.Empty) return null;
        var userId = CurrentUserId;
        var isParticipant = await _db.InstitutionConversationParticipants
            .AnyAsync(item => item.ConversationId == conversationId && item.UserId == userId, cancellationToken);
        if (!isParticipant) return null;

        var conversation = await _db.InstitutionConversations.AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == conversationId, cancellationToken);
        if (conversation is null) return null;

        var participants = await GetParticipantsAsync(conversationId, cancellationToken);
        var messages = await _db.InstitutionMessages.AsNoTracking()
            .Where(item => item.ConversationId == conversationId)
            .OrderByDescending(item => item.SentAt)
            .Take(500)
            .ToListAsync(cancellationToken);
        messages.Reverse();
        var mapped = new List<MessageResponse>(messages.Count);
        foreach (var message in messages) mapped.Add(await MapMessageAsync(message, cancellationToken));

        return new ConversationDetailResponse(conversation.Id, conversation.Subject, conversation.CreatedAt, participants, mapped);
    }

    public async Task<ConversationSummaryResponse> CreateConversationAsync(CreateConversationRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var userId = CurrentUserId;
        var institutionId = InstitutionId;
        if (string.IsNullOrWhiteSpace(request.Subject) || request.Subject.Trim().Length > 160)
            throw new ArgumentException("El asunto es obligatorio y no puede superar 160 caracteres.");
        if (string.IsNullOrWhiteSpace(request.Body) || request.Body.Trim().Length > 5000)
            throw new ArgumentException("El mensaje inicial es obligatorio y no puede superar 5000 caracteres.");
        if (request.ParticipantUserIds is null || request.ParticipantUserIds.Count is < 1 or > 19)
            throw new ArgumentException("Selecciona entre 1 y 19 destinatarios.");

        var participantIds = request.ParticipantUserIds
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Select(value => value.Trim())
            .Append(userId)
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        if (participantIds.Length > 20) throw new ArgumentException("Una conversación admite hasta 20 participantes.");

        var memberships = await _db.UserInstitutions.AsNoTracking()
            .Where(item => item.InstitutionId == institutionId
                && participantIds.Contains(item.UserId)
                && item.Status == MembershipStatus.Active)
            .Select(item => new { item.UserId, item.AccountType })
            .ToListAsync(cancellationToken);
        if (memberships.Count != participantIds.Length)
            throw new ArgumentException("Uno o más destinatarios no pertenecen activamente a esta institución.");
        var currentAccountType = memberships.Single(item => item.UserId == userId).AccountType;
        if (string.Equals(currentAccountType, "Teacher", StringComparison.OrdinalIgnoreCase)
            && memberships.Any(item => item.UserId != userId
                && item.AccountType is "Student" or "Guardian" or "Tutor"))
            throw new ArgumentException("Los docentes solo pueden iniciar conversaciones con personal institucional y otros docentes.");

        var now = DateTimeOffset.UtcNow;
        var conversation = new InstitutionConversation(institutionId, request.Subject, userId, now);
        _db.InstitutionConversations.Add(conversation);
        foreach (var participantId in participantIds)
            _db.InstitutionConversationParticipants.Add(new InstitutionConversationParticipant(
                conversation.Id, institutionId, participantId, now, participantId == userId ? now : null));

        var initialMessage = new InstitutionMessage(conversation.Id, institutionId, userId, request.Body, now);
        _db.InstitutionMessages.Add(initialMessage);
        conversation.Touch(now);
        await _db.SaveChangesAsync(cancellationToken);

        return new ConversationSummaryResponse(conversation.Id, conversation.Subject, userId, now, now, 0,
            await GetParticipantsAsync(conversation.Id, cancellationToken),
            await MapMessageAsync(initialMessage, cancellationToken));
    }

    public async Task<MessageResponse?> SendMessageAsync(Guid conversationId, string body, CancellationToken cancellationToken)
    {
        var userId = CurrentUserId;
        var conversation = await _db.InstitutionConversations
            .SingleOrDefaultAsync(item => item.Id == conversationId, cancellationToken);
        if (conversation is null) return null;

        var participants = await _db.InstitutionConversationParticipants
            .Where(item => item.ConversationId == conversationId)
            .ToListAsync(cancellationToken);
        if (participants.All(item => item.UserId != userId)) return null;

        var now = DateTimeOffset.UtcNow;
        var message = new InstitutionMessage(conversationId, InstitutionId, userId, body, now);
        _db.InstitutionMessages.Add(message);
        conversation.Touch(now);

        foreach (var participant in participants.Where(item => item.UserId != userId))
        {
            _db.InstitutionNotifications.Add(new InstitutionNotification(
                InstitutionId, participant.UserId, "message", "Nuevo mensaje",
                "Tienes un nuevo mensaje en EduNation.", "/messages",
                $"message:{message.Id:N}:{participant.UserId}"));
        }

        await _db.SaveChangesAsync(cancellationToken);
        return await MapMessageAsync(message, cancellationToken);
    }

    public async Task<bool> MarkConversationReadAsync(Guid conversationId, CancellationToken cancellationToken)
    {
        var participant = await _db.InstitutionConversationParticipants
            .SingleOrDefaultAsync(item => item.ConversationId == conversationId && item.UserId == CurrentUserId, cancellationToken);
        if (participant is null) return false;
        participant.MarkRead(DateTimeOffset.UtcNow);
        await _db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<IReadOnlyList<MessagingRecipientResponse>> GetRecipientsAsync(string? search, CancellationToken cancellationToken)
    {
        var userId = CurrentUserId;
        var currentAccountType = await _db.UserInstitutions.AsNoTracking()
            .Where(item => item.InstitutionId == InstitutionId && item.UserId == userId && item.Status == MembershipStatus.Active)
            .Select(item => item.AccountType).SingleOrDefaultAsync(cancellationToken);
        var query = from membership in _db.UserInstitutions.AsNoTracking()
                    join user in _db.Users.AsNoTracking() on membership.UserId equals user.Id
                    where membership.InstitutionId == InstitutionId
                        && membership.Status == MembershipStatus.Active
                        && membership.UserId != userId
                    select new { user.Id, Email = user.Email ?? string.Empty, membership.AccountType };
        if (string.Equals(currentAccountType, "Teacher", StringComparison.OrdinalIgnoreCase))
            query = query.Where(item => item.AccountType == "Staff" || item.AccountType == "Teacher");
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(item => item.Email.Contains(term));
        }
        return await query.OrderBy(item => item.Email).Take(100)
            .Select(item => new MessagingRecipientResponse(item.Id, item.Email, item.AccountType))
            .ToListAsync(cancellationToken);
    }

    private async Task<IReadOnlyList<ConversationParticipantResponse>> GetParticipantsAsync(Guid conversationId, CancellationToken cancellationToken)
    {
        return await (from participant in _db.InstitutionConversationParticipants.AsNoTracking()
                      join user in _db.Users.AsNoTracking() on participant.UserId equals user.Id
                      where participant.ConversationId == conversationId
                      orderby user.Email
                      select new ConversationParticipantResponse(participant.UserId, user.Email ?? string.Empty, participant.JoinedAt))
            .ToListAsync(cancellationToken);
    }

    private async Task<MessageResponse> MapMessageAsync(InstitutionMessage message, CancellationToken cancellationToken)
    {
        var email = await _db.Users.AsNoTracking()
            .Where(item => item.Id == message.SenderUserId)
            .Select(item => item.Email)
            .SingleOrDefaultAsync(cancellationToken);
        return new MessageResponse(message.Id, message.SenderUserId, email ?? string.Empty, message.Body, message.SentAt);
    }
}
