using EduNation.Application.Messaging;

namespace EduNation.Application.Abstractions.Persistence;

public interface IInstitutionMessagingService
{
    Task<IReadOnlyList<ConversationSummaryResponse>> GetInboxAsync(CancellationToken cancellationToken);
    Task<ConversationDetailResponse?> GetConversationAsync(Guid conversationId, CancellationToken cancellationToken);
    Task<ConversationSummaryResponse> CreateConversationAsync(CreateConversationRequest request, CancellationToken cancellationToken);
    Task<MessageResponse?> SendMessageAsync(Guid conversationId, string body, CancellationToken cancellationToken);
    Task<bool> MarkConversationReadAsync(Guid conversationId, CancellationToken cancellationToken);
    Task<IReadOnlyList<MessagingRecipientResponse>> GetRecipientsAsync(string? search, CancellationToken cancellationToken);
}
