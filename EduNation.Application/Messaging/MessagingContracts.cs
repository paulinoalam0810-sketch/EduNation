namespace EduNation.Application.Messaging;

public sealed record CreateConversationRequest(string Subject, string Body, IReadOnlyList<string> ParticipantUserIds);
public sealed record SendMessageRequest(string Body);
public sealed record ConversationParticipantResponse(string UserId, string Email, DateTimeOffset JoinedAt);
public sealed record MessageResponse(Guid Id, string SenderUserId, string SenderEmail, string Body, DateTimeOffset SentAt);
public sealed record ConversationSummaryResponse(Guid Id, string Subject, string CreatedByUserId, DateTimeOffset CreatedAt, DateTimeOffset LastMessageAt, int UnreadCount, IReadOnlyList<ConversationParticipantResponse> Participants, MessageResponse? LastMessage);
public sealed record ConversationDetailResponse(Guid Id, string Subject, DateTimeOffset CreatedAt, IReadOnlyList<ConversationParticipantResponse> Participants, IReadOnlyList<MessageResponse> Messages);
public sealed record MessagingRecipientResponse(string UserId, string Email, string AccountType);
