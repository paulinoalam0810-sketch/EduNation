using EduNation.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduNation.Infrastructure.Persistence.Configurations;

public sealed class InstitutionRolePermissionConfiguration : IEntityTypeConfiguration<InstitutionRolePermission>
{
    public void Configure(EntityTypeBuilder<InstitutionRolePermission> builder)
    {
        builder.ToTable("InstitutionRolePermissions");
        builder.HasKey(x => new { x.InstitutionId, x.InstitutionRoleId, x.PermissionCode });
        builder.Property(x => x.PermissionCode).HasMaxLength(120);
        builder.HasOne<InstitutionRole>().WithMany()
            .HasForeignKey(x => new { x.InstitutionId, x.InstitutionRoleId })
            .HasPrincipalKey(role => new { role.InstitutionId, role.Id })
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<PermissionDefinition>().WithMany().HasForeignKey(x => x.PermissionCode).OnDelete(DeleteBehavior.Restrict);
    }
}
