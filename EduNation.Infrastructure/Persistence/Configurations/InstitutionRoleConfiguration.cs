using EduNation.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduNation.Infrastructure.Persistence.Configurations;

public sealed class InstitutionRoleConfiguration : IEntityTypeConfiguration<InstitutionRole>
{
    public void Configure(EntityTypeBuilder<InstitutionRole> builder)
    {
        builder.ToTable("InstitutionRoles");
        builder.HasKey(x => x.Id);
        builder.HasAlternateKey(x => new { x.InstitutionId, x.Id });
        builder.Property(x => x.Name).HasMaxLength(80).IsRequired();
        builder.Property(x => x.NormalizedName).HasMaxLength(80).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(300);
        builder.HasIndex(x => new { x.InstitutionId, x.NormalizedName }).IsUnique();
        builder.HasOne<Institution>().WithMany().HasForeignKey(x => x.InstitutionId).OnDelete(DeleteBehavior.Restrict);
    }
}
