using EduNation.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduNation.Infrastructure.Persistence.Configurations;

public sealed class UserInstitutionRoleConfiguration : IEntityTypeConfiguration<UserInstitutionRole>
{
    public void Configure(EntityTypeBuilder<UserInstitutionRole> builder)
    {
        builder.ToTable("UserInstitutionRoles");
        builder.HasKey(x => new { x.UserId, x.InstitutionId, x.InstitutionRoleId });
        builder.HasIndex(x => new { x.UserId, x.InstitutionId }).IsUnique();
        builder.Property(x => x.UserId).HasMaxLength(450);
        builder.HasOne<InstitutionRole>().WithMany()
            .HasForeignKey(x => new { x.InstitutionId, x.InstitutionRoleId })
            .HasPrincipalKey(role => new { role.InstitutionId, role.Id })
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<UserInstitution>().WithMany()
            .HasForeignKey(x => new { x.UserId, x.InstitutionId })
            .HasPrincipalKey(membership => new { membership.UserId, membership.InstitutionId })
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Institution>().WithMany().HasForeignKey(x => x.InstitutionId).OnDelete(DeleteBehavior.Restrict);
    }
}
