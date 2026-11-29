using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using EduNation.Domain.Entities;

namespace EduNation.Infrastructure.Persistence.Configurations
{
    public class AttendanceConfiguration : IEntityTypeConfiguration<Attendance>
    {
        public void Configure(EntityTypeBuilder<Attendance> builder)
        {
            builder.ToTable("Attendances");
            builder.HasKey(attendance => attendance.Id);
            builder.Property(attendance => attendance.Id).ValueGeneratedNever();
            builder.Property(attendance => attendance.EnrollmentId).IsRequired();
            builder.Property(attendance => attendance.AttendanceSessionId);
            builder.Property(attendance => attendance.Date).IsRequired();
            builder.Property(attendance => attendance.Status).IsRequired();
            builder.Property(attendance => attendance.CreatedAt).IsRequired();
            builder.Property(attendance => attendance.InstitutionId).IsRequired();

            builder.HasAlternateKey(attendance => new { attendance.InstitutionId, attendance.Id });

            builder.HasOne<Institution>()
                .WithMany()
                .HasForeignKey(attendance => attendance.InstitutionId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(attendance => new { attendance.InstitutionId, attendance.EnrollmentId, attendance.Date })
                .IsUnique()
                .HasFilter("[AttendanceSessionId] IS NULL");

            builder.HasIndex(attendance => new { attendance.InstitutionId, attendance.EnrollmentId, attendance.AttendanceSessionId })
                .IsUnique()
                .HasFilter("[AttendanceSessionId] IS NOT NULL");

            builder.HasOne<AttendanceSession>()
                .WithMany()
                .HasForeignKey(attendance => new { attendance.InstitutionId, attendance.AttendanceSessionId })
                .HasPrincipalKey(session => new { session.InstitutionId, session.Id })
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne<Enrollment>()
                .WithMany()
                .HasForeignKey(attendance => new { attendance.InstitutionId, attendance.EnrollmentId })
                .HasPrincipalKey(enrollment => new { enrollment.InstitutionId, enrollment.Id })
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
