using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using EduNation.Domain.Entities;

namespace EduNation.Infrastructure.Persistence.Configurations
{
    public class EnrollmentConfiguration : IEntityTypeConfiguration<Enrollment>
    {
        public void Configure(EntityTypeBuilder<Enrollment> builder)
        {
            builder.ToTable("Enrollments");
            builder.HasKey(enrollment => enrollment.Id);
            builder.Property(enrollment => enrollment.Id).ValueGeneratedNever();
            builder.Property(enrollment => enrollment.StudentId).IsRequired();
            builder.Property(enrollment => enrollment.CourseSectionId).IsRequired();
            builder.Property(enrollment => enrollment.EnrolledAt).IsRequired();
            builder.Property(enrollment => enrollment.Status).IsRequired();
            builder.Property(enrollment => enrollment.CreatedAt).IsRequired();
            builder.Property(enrollment => enrollment.InstitutionId).IsRequired();

            builder.HasAlternateKey(enrollment => new { enrollment.InstitutionId, enrollment.Id });

            builder.HasIndex(enrollment => new { enrollment.InstitutionId, enrollment.StudentId, enrollment.CourseSectionId })
                .IsUnique()
                .HasFilter("[Status] = 0");

            builder.HasOne<Institution>()
                .WithMany()
                .HasForeignKey(enrollment => enrollment.InstitutionId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne<Student>()
                .WithMany()
                .HasForeignKey(enrollment => new { enrollment.InstitutionId, enrollment.StudentId })
                .HasPrincipalKey(student => new { student.InstitutionId, student.Id })
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne<CourseSection>()
                .WithMany()
                .HasForeignKey(enrollment => new { enrollment.InstitutionId, enrollment.CourseSectionId })
                .HasPrincipalKey(section => new { section.InstitutionId, section.Id })
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}