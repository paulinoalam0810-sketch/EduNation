using EduNation.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduNation.Infrastructure.Persistence.Configurations;

public sealed class InstitutionConversationParticipantConfiguration : IEntityTypeConfiguration<InstitutionConversationParticipant>
{
    public void Configure(EntityTypeBuilder<InstitutionConversationParticipant> builder)
    {
        builder.ToTable("InstitutionConversationParticipants");
        builder.HasKey(item => new { item.ConversationId, item.UserId });
        builder.Property(item => item.InstitutionId).IsRequired();
        builder.Property(item => item.UserId).HasMaxLength(450).IsRequired();
        builder.Property(item => item.JoinedAt).IsRequired();
        builder.HasIndex(item => new { item.InstitutionId, item.UserId, item.ConversationId });
        builder.HasOne<InstitutionConversation>().WithMany()
            .HasForeignKey(item => new { item.InstitutionId, item.ConversationId })
            .HasPrincipalKey(item => new { item.InstitutionId, item.Id })
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<IdentityUser>().WithMany().HasForeignKey(item => item.UserId).OnDelete(DeleteBehavior.Restrict);
    }
}
