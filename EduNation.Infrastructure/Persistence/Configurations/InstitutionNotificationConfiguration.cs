using EduNation.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduNation.Infrastructure.Persistence.Configurations;

public sealed class InstitutionNotificationConfiguration : IEntityTypeConfiguration<InstitutionNotification>
{
    public void Configure(EntityTypeBuilder<InstitutionNotification> builder)
    {
        builder.ToTable("InstitutionNotifications");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Id).ValueGeneratedNever();
        builder.Property(item => item.InstitutionId).IsRequired();
        builder.Property(item => item.RecipientUserId).HasMaxLength(450).IsRequired();
        builder.Property(item => item.Type).HasMaxLength(50).IsRequired();
        builder.Property(item => item.Title).HasMaxLength(160).IsRequired();
        builder.Property(item => item.Message).HasMaxLength(1000).IsRequired();
        builder.Property(item => item.ActionUrl).HasMaxLength(512);
        builder.Property(item => item.DeduplicationKey).HasMaxLength(160).IsRequired();
        builder.Property(item => item.CreatedAt).IsRequired();

        builder.HasIndex(item => new { item.InstitutionId, item.RecipientUserId, item.CreatedAt })
            .HasDatabaseName("IX_InstitutionNotifications_Recipient_CreatedAt");
        builder.HasIndex(item => new { item.InstitutionId, item.RecipientUserId, item.DeduplicationKey })
            .IsUnique()
            .HasDatabaseName("UX_InstitutionNotifications_Recipient_Deduplication");

        builder.HasOne<Institution>().WithMany()
            .HasForeignKey(item => item.InstitutionId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<IdentityUser>().WithMany()
            .HasForeignKey(item => item.RecipientUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
