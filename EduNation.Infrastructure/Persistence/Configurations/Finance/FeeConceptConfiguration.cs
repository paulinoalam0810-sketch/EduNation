using EduNation.Domain.Entities;
using EduNation.Domain.Entities.Finance;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduNation.Infrastructure.Persistence.Configurations.Finance;

public sealed class FeeConceptConfiguration : IEntityTypeConfiguration<FeeConcept>
{
    public void Configure(EntityTypeBuilder<FeeConcept> builder)
    {
        builder.ToTable("FeeConcepts");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Id).ValueGeneratedNever();
        builder.Property(item => item.InstitutionId).IsRequired();
        builder.Property(item => item.Code).IsRequired().HasMaxLength(32);
        builder.Property(item => item.Name).IsRequired().HasMaxLength(120);
        builder.Property(item => item.CurrencyCode).IsRequired().HasMaxLength(3);
        builder.Property(item => item.Description).HasMaxLength(500);
        builder.Property(item => item.Category).HasConversion<string>().HasMaxLength(24);
        builder.Property(item => item.DefaultAmount).HasPrecision(18, 2);
        builder.Property(item => item.IsActive).IsRequired();
        builder.Property(item => item.CreatedAt).IsRequired();
        builder.HasAlternateKey(item => new { item.InstitutionId, item.Id });
        builder.HasIndex(item => new { item.InstitutionId, item.Code }).IsUnique();
        builder.HasOne<Institution>().WithMany().HasForeignKey(item => item.InstitutionId).OnDelete(DeleteBehavior.Restrict);
    }
}
