using EduNation.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduNation.Infrastructure.Persistence.Configurations;

public sealed class InstitutionInvitationConfiguration : IEntityTypeConfiguration<InstitutionInvitation>
{
    public void Configure(EntityTypeBuilder<InstitutionInvitation> builder)
    {
        builder.ToTable("InstitutionInvitations");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Email).HasMaxLength(256).IsRequired();
        builder.Property(x => x.TokenHash).HasMaxLength(64).IsRequired();
        builder.Property(x => x.InvitedByUserId).HasMaxLength(450).IsRequired();
        builder.HasIndex(x => x.TokenHash).IsUnique();
        builder.HasIndex(x => new { x.InstitutionId, x.Email });
        builder.HasOne<Institution>().WithMany().HasForeignKey(x => x.InstitutionId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Microsoft.AspNetCore.Identity.IdentityUser>().WithMany()
            .HasForeignKey(x => x.InvitedByUserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<InstitutionRole>().WithMany()
            .HasForeignKey(x => new { x.InstitutionId, x.InstitutionRoleId })
            .HasPrincipalKey(role => new { role.InstitutionId, role.Id })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
