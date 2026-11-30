using EduNation.Domain.Entities;
using EduNation.Domain.Entities.Finance;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduNation.Infrastructure.Persistence.Configurations.Finance;

public sealed class StudentChargeAdjustmentConfiguration : IEntityTypeConfiguration<StudentChargeAdjustment>
{
    public void Configure(EntityTypeBuilder<StudentChargeAdjustment> builder)
    {
        builder.ToTable("StudentChargeAdjustments");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Id).ValueGeneratedNever();
        builder.Property(item => item.InstitutionId).IsRequired();
        builder.Property(item => item.StudentChargeId).IsRequired();
        builder.Property(item => item.Type).HasConversion<string>().HasMaxLength(20);
        builder.Property(item => item.Amount).HasPrecision(18, 2).IsRequired();
        builder.Property(item => item.Reason).IsRequired().HasMaxLength(300);
        builder.Property(item => item.ApprovedByUserId).IsRequired().HasMaxLength(450);
        builder.Property(item => item.CreatedAt).IsRequired();
        builder.HasAlternateKey(item => new { item.InstitutionId, item.Id });
        builder.HasOne<Institution>().WithMany().HasForeignKey(item => item.InstitutionId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<StudentCharge>().WithMany()
            .HasForeignKey(item => new { item.InstitutionId, item.StudentChargeId })
            .HasPrincipalKey(item => new { item.InstitutionId, item.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}
