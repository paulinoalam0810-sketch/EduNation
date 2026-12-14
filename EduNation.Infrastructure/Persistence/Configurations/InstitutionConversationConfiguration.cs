using EduNation.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduNation.Infrastructure.Persistence.Configurations;

public sealed class InstitutionConversationConfiguration : IEntityTypeConfiguration<InstitutionConversation>
{
    public void Configure(EntityTypeBuilder<InstitutionConversation> builder)
    {
        builder.ToTable("InstitutionConversations");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Id).ValueGeneratedNever();
        builder.Property(item => item.InstitutionId).IsRequired();
        builder.Property(item => item.Subject).HasMaxLength(160).IsRequired();
        builder.Property(item => item.CreatedByUserId).HasMaxLength(450).IsRequired();
        builder.Property(item => item.CreatedAt).IsRequired();
        builder.Property(item => item.LastMessageAt).IsRequired();
        builder.HasAlternateKey(item => new { item.InstitutionId, item.Id });
        builder.HasIndex(item => new { item.InstitutionId, item.LastMessageAt });
        builder.HasOne<Institution>().WithMany().HasForeignKey(item => item.InstitutionId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<IdentityUser>().WithMany().HasForeignKey(item => item.CreatedByUserId).OnDelete(DeleteBehavior.Restrict);
    }
}
