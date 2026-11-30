using EduNation.Domain.Entities;
using EduNation.Domain.Entities.Finance;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduNation.Infrastructure.Persistence.Configurations.Finance;

public sealed class InstitutionFinanceSettingsConfiguration : IEntityTypeConfiguration<InstitutionFinanceSettings>
{
    public void Configure(EntityTypeBuilder<InstitutionFinanceSettings> builder)
    {
        builder.ToTable("InstitutionFinanceSettings");
        builder.HasKey(item => item.InstitutionId);
        builder.Property(item => item.InstitutionId).ValueGeneratedNever();
        builder.Property(item => item.CurrencyCode).IsRequired().HasMaxLength(3);
        builder.Property(item => item.UpdatedAt).IsRequired();
        builder.HasOne<Institution>().WithOne()
            .HasForeignKey<InstitutionFinanceSettings>(item => item.InstitutionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
