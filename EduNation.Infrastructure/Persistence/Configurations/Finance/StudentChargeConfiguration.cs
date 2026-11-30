using EduNation.Domain.Entities;
using EduNation.Domain.Entities.Finance;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduNation.Infrastructure.Persistence.Configurations.Finance;

public sealed class StudentChargeConfiguration : IEntityTypeConfiguration<StudentCharge>
{
    public void Configure(EntityTypeBuilder<StudentCharge> builder)
    {
        builder.ToTable("StudentCharges");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Id).ValueGeneratedNever();
        builder.Property(item => item.InstitutionId).IsRequired();
        builder.Property(item => item.StudentId).IsRequired();
        builder.Property(item => item.FeeConceptId).IsRequired();
        builder.Property(item => item.Description).IsRequired().HasMaxLength(250);
        builder.Property(item => item.CurrencyCode).IsRequired().HasMaxLength(3);
        builder.Property(item => item.Amount).HasPrecision(18, 2).IsRequired();
        builder.Property(item => item.AdjustedAmount).HasPrecision(18, 2).IsRequired();
        builder.Property(item => item.PaidAmount).HasPrecision(18, 2).IsRequired();
        builder.Ignore(item => item.Balance);
        builder.Property(item => item.DueDate).IsRequired();
        builder.Property(item => item.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(item => item.CreatedAt).IsRequired();
        builder.Property(item => item.ConcurrencyStamp).IsRequired().IsConcurrencyToken();
        builder.HasAlternateKey(item => new { item.InstitutionId, item.Id });
        builder.HasIndex(item => new { item.InstitutionId, item.StudentId, item.DueDate });
        builder.HasOne<Institution>().WithMany().HasForeignKey(item => item.InstitutionId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Student>().WithMany()
            .HasForeignKey(item => new { item.InstitutionId, item.StudentId })
            .HasPrincipalKey(item => new { item.InstitutionId, item.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<FeeConcept>().WithMany()
            .HasForeignKey(item => new { item.InstitutionId, item.FeeConceptId })
            .HasPrincipalKey(item => new { item.InstitutionId, item.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<AcademicPeriod>().WithMany()
            .HasForeignKey(item => new { item.InstitutionId, item.AcademicPeriodId })
            .HasPrincipalKey(item => new { item.InstitutionId, item.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}
