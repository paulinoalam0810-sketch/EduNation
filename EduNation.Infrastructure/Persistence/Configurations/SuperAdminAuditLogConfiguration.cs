using EduNation.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduNation.Infrastructure.Persistence.Configurations;

public sealed class SuperAdminAuditLogConfiguration : IEntityTypeConfiguration<SuperAdminAuditLog>
{
    public void Configure(EntityTypeBuilder<SuperAdminAuditLog> builder)
    {
        builder.ToTable("SuperAdminAuditLogs");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.ActorUserId).HasMaxLength(450).IsRequired();
        builder.Property(item => item.Action).HasMaxLength(100).IsRequired();
        builder.Property(item => item.Reason).HasMaxLength(500).IsRequired();
        builder.Property(item => item.TargetUserId).HasMaxLength(450);
        builder.Property(item => item.Metadata).HasMaxLength(4000);
        builder.HasIndex(item => new { item.ActorUserId, item.CreatedAt });
        builder.HasIndex(item => new { item.InstitutionId, item.CreatedAt });
    }
}
