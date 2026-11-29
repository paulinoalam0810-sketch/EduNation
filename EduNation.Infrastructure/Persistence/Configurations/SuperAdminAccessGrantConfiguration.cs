using EduNation.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduNation.Infrastructure.Persistence.Configurations;

public sealed class SuperAdminAccessGrantConfiguration : IEntityTypeConfiguration<SuperAdminAccessGrant>
{
    public void Configure(EntityTypeBuilder<SuperAdminAccessGrant> builder)
    {
        builder.ToTable("SuperAdminAccessGrants");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.UserId).HasMaxLength(450).IsRequired();
        builder.Property(item => item.Reason).HasMaxLength(500).IsRequired();
        builder.HasIndex(item => new { item.UserId, item.InstitutionId, item.ExpiresAt });
        builder.HasIndex(item => item.UserId)
            .IsUnique()
            .HasFilter("[RevokedAt] IS NULL");
        builder.HasOne<Microsoft.AspNetCore.Identity.IdentityUser>().WithMany()
            .HasForeignKey(item => item.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Institution>().WithMany()
            .HasForeignKey(item => item.InstitutionId).OnDelete(DeleteBehavior.Restrict);
    }
}
