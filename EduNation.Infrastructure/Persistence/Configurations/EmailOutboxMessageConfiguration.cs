using EduNation.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduNation.Infrastructure.Persistence.Configurations;

public sealed class EmailOutboxMessageConfiguration : IEntityTypeConfiguration<EmailOutboxMessage>
{
    public void Configure(EntityTypeBuilder<EmailOutboxMessage> builder)
    {
        builder.ToTable("EmailOutboxMessages");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Recipient).HasMaxLength(256).IsRequired();
        builder.Property(item => item.ProtectedPayload).HasMaxLength(20000).IsRequired();
        builder.Property(item => item.LastError).HasMaxLength(1000);
        builder.HasIndex(item => new { item.SentAt, item.DeadLetteredAt, item.NextAttemptAt, item.NotAfter, item.LeaseExpiresAt, item.CreatedAt });
        builder.HasIndex(item => item.RelatedEntityId);
    }
}