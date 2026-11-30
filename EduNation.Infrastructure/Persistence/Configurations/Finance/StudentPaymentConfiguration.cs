using EduNation.Domain.Entities;
using EduNation.Domain.Entities.Finance;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduNation.Infrastructure.Persistence.Configurations.Finance;

public sealed class StudentPaymentConfiguration : IEntityTypeConfiguration<StudentPayment>
{
    public void Configure(EntityTypeBuilder<StudentPayment> builder)
    {
        builder.ToTable("StudentPayments");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Id).ValueGeneratedNever();
        builder.Property(item => item.InstitutionId).IsRequired();
        builder.Property(item => item.StudentId).IsRequired();
        builder.Property(item => item.ReceiptNumber).IsRequired().HasMaxLength(32);
        builder.Property(item => item.PaymentDate).IsRequired();
        builder.Property(item => item.Amount).HasPrecision(18, 2).IsRequired();
        builder.Property(item => item.CurrencyCode).IsRequired().HasMaxLength(3);
        builder.Property(item => item.Method).HasConversion<string>().HasMaxLength(20);
        builder.Property(item => item.Reference).HasMaxLength(80);
        builder.Property(item => item.Notes).HasMaxLength(500);
        builder.Property(item => item.CreatedByUserId).IsRequired().HasMaxLength(450);
        builder.Property(item => item.CreatedAt).IsRequired();
        builder.HasAlternateKey(item => new { item.InstitutionId, item.Id });
        builder.HasIndex(item => new { item.InstitutionId, item.ReceiptNumber }).IsUnique();
        builder.HasIndex(item => new { item.InstitutionId, item.StudentId, item.PaymentDate });
        builder.HasOne<Institution>().WithMany().HasForeignKey(item => item.InstitutionId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Student>().WithMany()
            .HasForeignKey(item => new { item.InstitutionId, item.StudentId })
            .HasPrincipalKey(item => new { item.InstitutionId, item.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}
