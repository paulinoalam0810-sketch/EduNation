using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using EduNation.Domain.Entities;

namespace EduNation.Infrastructure.Persistence.Configurations
{
    public class StudentConfiguration : IEntityTypeConfiguration<Student>
    {
        public void Configure(EntityTypeBuilder<Student> builder)
        {
            builder.ToTable("Students");
            builder.HasKey(student => student.Id);
            builder.Property(student => student.Id).ValueGeneratedNever();
            builder.Property(student => student.FirstName).IsRequired().HasMaxLength(100);
            builder.Property(student => student.LastName).IsRequired().HasMaxLength(100);
            builder.Property(student => student.Email).IsRequired().HasMaxLength(254);
            builder.Property(student => student.DateOfBirth).IsRequired();
            builder.Property(student => student.CreatedAt).IsRequired();
            builder.Property(student => student.IsActive).IsRequired();
            builder.Property(student => student.InstitutionId).IsRequired();

            builder.HasAlternateKey(student => new { student.InstitutionId, student.Id });

            builder.HasIndex(student => new { student.InstitutionId, student.Email })
                .IsUnique();

            builder.HasOne<Campus>()
                .WithMany()
                .HasForeignKey(student => new { student.InstitutionId, student.CampusId })
                .HasPrincipalKey(campus => new { campus.InstitutionId, campus.Id })
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne<Institution>()
                .WithMany()
                .HasForeignKey(student => student.InstitutionId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
