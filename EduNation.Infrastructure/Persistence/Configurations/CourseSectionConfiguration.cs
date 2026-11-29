using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using EduNation.Domain.Entities;

namespace EduNation.Infrastructure.Persistence.Configurations
{
    public class CourseSectionConfiguration : IEntityTypeConfiguration<CourseSection>
    {
        public void Configure(EntityTypeBuilder<CourseSection> builder)
        {
            builder.ToTable("CourseSections");
            builder.HasKey(section => section.Id);
            builder.Property(section => section.Id).ValueGeneratedNever();
            builder.Property(section => section.CourseId).IsRequired();
            builder.Property(section => section.InstitutionSubjectId).IsRequired();
            builder.Property(section => section.AcademicPeriodId).IsRequired();
            builder.Property(section => section.TeacherId);
            builder.Property(section => section.Code).IsRequired().HasMaxLength(32);
            builder.Property(section => section.Name).HasMaxLength(150);
            builder.Property(section => section.Capacity).IsRequired();
            builder.Property(section => section.CreatedAt).IsRequired();
            builder.Property(section => section.IsActive).IsRequired();
            builder.Property(section => section.InstitutionId).IsRequired();

            builder.HasAlternateKey(section => new { section.InstitutionId, section.Id });

            builder.HasOne<Institution>()
                .WithMany()
                .HasForeignKey(section => section.InstitutionId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(section => new { section.InstitutionId, section.CourseId, section.AcademicPeriodId, section.Code })
                .IsUnique()
                .HasFilter("[IsActive] = 1");

            builder.HasOne<Course>()
                .WithMany()
                .HasForeignKey(section => new { section.InstitutionId, section.CourseId })
                .HasPrincipalKey(course => new { course.InstitutionId, course.Id })
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne<InstitutionSubject>()
                .WithMany()
                .HasForeignKey(section => new { section.InstitutionId, section.InstitutionSubjectId })
                .HasPrincipalKey(subject => new { subject.InstitutionId, subject.Id })
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne<AcademicPeriod>()
                .WithMany()
                .HasForeignKey(section => new { section.InstitutionId, section.AcademicPeriodId })
                .HasPrincipalKey(period => new { period.InstitutionId, period.Id })
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne<Teacher>()
                .WithMany()
                .HasForeignKey(section => new { section.InstitutionId, section.TeacherId })
                .HasPrincipalKey(teacher => new { teacher.InstitutionId, teacher.Id })
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
