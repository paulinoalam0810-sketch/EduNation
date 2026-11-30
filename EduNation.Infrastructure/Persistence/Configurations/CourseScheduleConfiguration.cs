using EduNation.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduNation.Infrastructure.Persistence.Configurations;

public sealed class CourseScheduleConfiguration : IEntityTypeConfiguration<CourseSchedule>
{
    public void Configure(EntityTypeBuilder<CourseSchedule> builder)
    {
        builder.ToTable("CourseSchedules", table =>
        {
            table.HasCheckConstraint("CK_CourseSchedules_TimeRange", "[StartTime] < [EndTime]");
        });

        builder.HasKey(item => item.Id);
        builder.Property(item => item.Id).ValueGeneratedNever();
        builder.Property(item => item.InstitutionId).IsRequired();
        builder.Property(item => item.CourseSectionId).IsRequired();
        builder.Property(item => item.DayOfWeek).HasConversion<string>().HasMaxLength(16).IsRequired();
        builder.Property(item => item.StartTime).IsRequired();
        builder.Property(item => item.EndTime).IsRequired();
        builder.Property(item => item.CampusId);
        builder.Property(item => item.Location).HasMaxLength(120);
        builder.Property(item => item.DeliveryMode).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(item => item.IsActive).IsRequired();
        builder.Property(item => item.CreatedAt).IsRequired();

        builder.HasAlternateKey(item => new { item.InstitutionId, item.Id });

        builder.HasOne<Institution>()
            .WithMany()
            .HasForeignKey(item => item.InstitutionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<CourseSection>()
            .WithMany()
            .HasForeignKey(item => new { item.InstitutionId, item.CourseSectionId })
            .HasPrincipalKey(item => new { item.InstitutionId, item.Id })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Campus>()
            .WithMany()
            .HasForeignKey(item => new { item.InstitutionId, item.CampusId })
            .HasPrincipalKey(item => new { item.InstitutionId, item.Id })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(item => new { item.InstitutionId, item.CourseSectionId, item.DayOfWeek, item.StartTime });
        builder.HasIndex(item => new { item.InstitutionId, item.CampusId, item.DayOfWeek, item.Location, item.StartTime });
    }
}
