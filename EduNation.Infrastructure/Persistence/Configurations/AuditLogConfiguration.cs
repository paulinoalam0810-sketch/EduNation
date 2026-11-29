using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using EduNation.Domain.Entities;
namespace EduNation.Infrastructure.Persistence.Configurations;
public sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
 public void Configure(EntityTypeBuilder<AuditLog> b){b.ToTable("AuditLogs");b.HasKey(x=>x.Id);b.Property(x=>x.Id).ValueGeneratedNever();b.Property(x=>x.InstitutionId).IsRequired();b.Property(x=>x.ActorUserId).HasMaxLength(256).IsRequired();b.Property(x=>x.EntityType).HasMaxLength(150).IsRequired();b.Property(x=>x.EntityId).HasMaxLength(100).IsRequired();b.Property(x=>x.Action).HasMaxLength(20).IsRequired();b.Property(x=>x.ChangedFields).HasMaxLength(2000).IsRequired();b.Property(x=>x.OccurredAt).IsRequired();b.HasOne<Institution>().WithMany().HasForeignKey(x=>x.InstitutionId).OnDelete(DeleteBehavior.Restrict);b.HasIndex(x=>new{x.InstitutionId,x.OccurredAt});b.HasIndex(x=>new{x.InstitutionId,x.EntityType,x.EntityId});}
}
