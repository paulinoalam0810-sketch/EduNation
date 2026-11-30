using EduNation.Domain.Entities;
using EduNation.Domain.Entities.Finance;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduNation.Infrastructure.Persistence.Configurations.Finance;

public sealed class PaymentAllocationConfiguration : IEntityTypeConfiguration<PaymentAllocation>
{
    public void Configure(EntityTypeBuilder<PaymentAllocation> builder)
    {
        builder.ToTable("PaymentAllocations");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Id).ValueGeneratedNever();
        builder.Property(item => item.InstitutionId).IsRequired();
        builder.Property(item => item.StudentPaymentId).IsRequired();
        builder.Property(item => item.StudentChargeId).IsRequired();
        builder.Property(item => item.Amount).HasPrecision(18, 2).IsRequired();
        builder.Property(item => item.CreatedAt).IsRequired();
        builder.HasAlternateKey(item => new { item.InstitutionId, item.Id });
        builder.HasIndex(item => new { item.InstitutionId, item.StudentPaymentId, item.StudentChargeId }).IsUnique();
        builder.HasOne<Institution>().WithMany().HasForeignKey(item => item.InstitutionId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<StudentPayment>().WithMany()
            .HasForeignKey(item => new { item.InstitutionId, item.StudentPaymentId })
            .HasPrincipalKey(item => new { item.InstitutionId, item.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<StudentCharge>().WithMany()
            .HasForeignKey(item => new { item.InstitutionId, item.StudentChargeId })
            .HasPrincipalKey(item => new { item.InstitutionId, item.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}
