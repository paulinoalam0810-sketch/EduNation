using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using EduNation.Domain.Entities;

namespace EduNation.Infrastructure.Persistence.Configurations
{
    public class InstitutionConfiguration : IEntityTypeConfiguration<Institution>
    {
        public void Configure(EntityTypeBuilder<Institution> builder)
        {
            builder.ToTable("Institutions");
            builder.HasKey(institution => institution.Id);
            builder.Property(institution => institution.Id).ValueGeneratedNever();
            builder.Property(institution => institution.Name).IsRequired().HasMaxLength(150);
            builder.Property(institution => institution.Code).IsRequired().HasMaxLength(32);
            builder.Property(institution => institution.ContactEmail).HasMaxLength(254);
            builder.Property(institution => institution.Phone).HasMaxLength(30);
            builder.Property(institution => institution.Website).HasMaxLength(200);
            builder.Property(institution => institution.Address).HasMaxLength(250);
            builder.Property(institution => institution.City).HasMaxLength(100);
            builder.Property(institution => institution.Province).HasMaxLength(100);
            builder.Property(institution => institution.Country).HasMaxLength(100);
            builder.HasIndex(institution => institution.Code).IsUnique();
            builder.Property(institution => institution.CreatedAt).IsRequired();
            builder.Property(institution => institution.IsActive).IsRequired();
        }
    }
}
