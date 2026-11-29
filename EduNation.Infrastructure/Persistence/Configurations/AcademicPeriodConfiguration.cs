using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using EduNation.Domain.Entities;

namespace EduNation.Infrastructure.Persistence.Configurations
{
    public class AcademicPeriodConfiguration : IEntityTypeConfiguration<AcademicPeriod>
    {
        public void Configure(EntityTypeBuilder<AcademicPeriod> builder)
        {
            builder.ToTable("AcademicPeriods");
            builder.HasKey(period => period.Id);
            builder.Property(period => period.Id).ValueGeneratedNever();
            builder.Property(period => period.Name).IsRequired().HasMaxLength(150);
            builder.Property(period => period.Code).IsRequired().HasMaxLength(32);
            builder.Property(period => period.StartDate).IsRequired();
            builder.Property(period => period.EndDate).IsRequired();
            builder.Property(period => period.CreatedAt).IsRequired();
            builder.Property(period => period.IsActive).IsRequired();
            builder.Property(period => period.InstitutionId).IsRequired();

            builder.HasAlternateKey(period => new { period.InstitutionId, period.Id });

            builder.HasIndex(period => new { period.InstitutionId, period.Code })
                .IsUnique();

            builder.HasOne<Institution>()
                .WithMany()
                .HasForeignKey(period => period.InstitutionId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}