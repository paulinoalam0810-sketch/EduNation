using EduNation.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduNation.Infrastructure.Persistence.Configurations;

public sealed class PrivacyRequestConfiguration : IEntityTypeConfiguration<PrivacyRequest>
{
    public void Configure(EntityTypeBuilder<PrivacyRequest> builder)
    {
        builder.ToTable("PrivacyRequests");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.InstitutionId).IsRequired();
        builder.Property(x => x.RequesterUserId).HasMaxLength(450).IsRequired();
        builder.Property(x => x.Type).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(2000);
        builder.Property(x => x.ResolutionNote).HasMaxLength(2000);
        builder.Property(x => x.ReviewedByUserId).HasMaxLength(450);
        builder.HasIndex(x => new { x.InstitutionId, x.RequesterUserId, x.RequestedAt });
        builder.HasIndex(x => new { x.InstitutionId, x.Status, x.RequestedAt });
        builder.HasOne<Institution>().WithMany().HasForeignKey(x => x.InstitutionId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class InstitutionDataRetentionPolicyConfiguration : IEntityTypeConfiguration<InstitutionDataRetentionPolicy>
{
    public void Configure(EntityTypeBuilder<InstitutionDataRetentionPolicy> builder)
    {
        builder.ToTable("InstitutionDataRetentionPolicies");
        builder.HasKey(x => x.InstitutionId);
        builder.Property(x => x.AcademicRecordsRetentionYears);
        builder.Property(x => x.FinancialRecordsRetentionYears);
        builder.Property(x => x.DocumentRetentionYears);
        builder.Property(x => x.InactiveAccountRetentionDays);
        builder.Property(x => x.PolicyNotes).HasMaxLength(2000);
        builder.Property(x => x.UpdatedByUserId).HasMaxLength(450).IsRequired();
        builder.Property(x => x.UpdatedAt).IsRequired();
        builder.HasOne<Institution>().WithMany().HasForeignKey(x => x.InstitutionId).OnDelete(DeleteBehavior.Restrict);
    }
}
