using EduNation.Domain.Entities;

namespace EduNation.Application.Tests;

public sealed class MessagingEntityTests
{
    [Fact]
    public void Conversation_RequiresInstitutionSubjectAndCreator()
    {
        Assert.Throws<ArgumentException>(() => new InstitutionConversation(Guid.Empty, "Asunto", "user-1", DateTimeOffset.UtcNow));
        Assert.Throws<ArgumentException>(() => new InstitutionConversation(Guid.NewGuid(), " ", "user-1", DateTimeOffset.UtcNow));
        Assert.Throws<ArgumentException>(() => new InstitutionConversation(Guid.NewGuid(), "Asunto", "", DateTimeOffset.UtcNow));
    }

    [Fact]
    public void Conversation_TouchUpdatesLastMessageTime()
    {
        var created = DateTimeOffset.UtcNow;
        var conversation = new InstitutionConversation(Guid.NewGuid(), "Asunto", "user-1", created);
        var updated = created.AddMinutes(5);

        conversation.Touch(updated);

        Assert.Equal(updated, conversation.LastMessageAt);
    }

    [Fact]
    public void NewRecipientStartsUnreadUntilTheConversationIsOpened()
    {
        var participant = new InstitutionConversationParticipant(Guid.NewGuid(), Guid.NewGuid(), "recipient-1", DateTimeOffset.UtcNow);
        Assert.Null(participant.LastReadAt);
    }

    [Fact]
    public void Participant_MarkReadNeverMovesReadCursorBackwards()
    {
        var joined = DateTimeOffset.UtcNow;
        var participant = new InstitutionConversationParticipant(Guid.NewGuid(), Guid.NewGuid(), "user-1", joined);
        var latest = joined.AddMinutes(10);

        participant.MarkRead(latest);
        participant.MarkRead(joined.AddMinutes(2));

        Assert.Equal(latest, participant.LastReadAt);
    }

    [Fact]
    public void Message_RequiresBodyAndEnforcesMaximumLength()
    {
        var conversationId = Guid.NewGuid();
        var institutionId = Guid.NewGuid();
        Assert.Throws<ArgumentException>(() => new InstitutionMessage(conversationId, institutionId, "user-1", " ", DateTimeOffset.UtcNow));
        Assert.Throws<ArgumentException>(() => new InstitutionMessage(conversationId, institutionId, "user-1", new string('x', 5001), DateTimeOffset.UtcNow));
    }

    [Fact]
    public void Message_PreservesTenantConversationAndSender()
    {
        var conversationId = Guid.NewGuid();
        var institutionId = Guid.NewGuid();

        var message = new InstitutionMessage(conversationId, institutionId, "user-1", "Hola", DateTimeOffset.UtcNow);

        Assert.Equal(conversationId, message.ConversationId);
        Assert.Equal(institutionId, message.InstitutionId);
        Assert.Equal("user-1", message.SenderUserId);
        Assert.Equal("Hola", message.Body);
    }
}
