using EduNation.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduNation.Infrastructure.Persistence.Configurations;

public sealed class InstitutionMessageConfiguration : IEntityTypeConfiguration<InstitutionMessage>
{
    public void Configure(EntityTypeBuilder<InstitutionMessage> builder)
    {
        builder.ToTable("InstitutionMessages");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Id).ValueGeneratedNever();
        builder.Property(item => item.InstitutionId).IsRequired();
        builder.Property(item => item.ConversationId).IsRequired();
        builder.Property(item => item.SenderUserId).HasMaxLength(450).IsRequired();
        builder.Property(item => item.Body).HasMaxLength(5000).IsRequired();
        builder.Property(item => item.SentAt).IsRequired();
        builder.HasIndex(item => new { item.InstitutionId, item.ConversationId, item.SentAt });
        builder.HasOne<InstitutionConversation>().WithMany()
            .HasForeignKey(item => new { item.InstitutionId, item.ConversationId })
            .HasPrincipalKey(item => new { item.InstitutionId, item.Id })
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<IdentityUser>().WithMany().HasForeignKey(item => item.SenderUserId).OnDelete(DeleteBehavior.Restrict);
    }
}
