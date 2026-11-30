using EduNation.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EduNation.Infrastructure.Persistence.Configurations;

public sealed class InstitutionDocumentConfiguration : IEntityTypeConfiguration<InstitutionDocument>
{
    public void Configure(EntityTypeBuilder<InstitutionDocument> builder)
    {
        builder.ToTable("InstitutionDocuments");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.InstitutionId).IsRequired();
        builder.Property(x => x.Category).HasMaxLength(60).IsRequired();
        builder.Property(x => x.OriginalFileName).HasMaxLength(255).IsRequired();
        builder.Property(x => x.ContentType).HasMaxLength(120).IsRequired();
        builder.Property(x => x.Length).IsRequired();
        builder.Property(x => x.Sha256).HasMaxLength(64).IsRequired();
        builder.Property(x => x.StorageKey).HasMaxLength(300).IsRequired();
        builder.Property(x => x.UploadedByUserId).HasMaxLength(450).IsRequired();
        builder.Property(x => x.DeletedByUserId).HasMaxLength(450);
        builder.HasAlternateKey(x => new { x.InstitutionId, x.Id });
        builder.HasIndex(x => new { x.InstitutionId, x.StudentId, x.CreatedAt });
        builder.HasIndex(x => new { x.InstitutionId, x.TeacherId, x.CreatedAt });
        builder.HasIndex(x => new { x.InstitutionId, x.Category, x.CreatedAt });
        builder.HasOne<Institution>().WithMany().HasForeignKey(x => x.InstitutionId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Student>().WithMany().HasForeignKey(x => new { x.InstitutionId, x.StudentId })
            .HasPrincipalKey(x => new { x.InstitutionId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Teacher>().WithMany().HasForeignKey(x => new { x.InstitutionId, x.TeacherId })
            .HasPrincipalKey(x => new { x.InstitutionId, x.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class InstitutionDocumentAccessLogConfiguration : IEntityTypeConfiguration<InstitutionDocumentAccessLog>
{
    public void Configure(EntityTypeBuilder<InstitutionDocumentAccessLog> builder)
    {
        builder.ToTable("InstitutionDocumentAccessLogs");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.InstitutionId).IsRequired();
        builder.Property(x => x.ActorUserId).HasMaxLength(450).IsRequired();
        builder.Property(x => x.Action).HasMaxLength(30).IsRequired();
        builder.HasIndex(x => new { x.InstitutionId, x.DocumentId, x.OccurredAt });
        builder.HasOne<InstitutionDocument>().WithMany()
            .HasForeignKey(x => new { x.InstitutionId, x.DocumentId })
            .HasPrincipalKey(x => new { x.InstitutionId, x.Id })
            .OnDelete(DeleteBehavior.Restrict);
    }
}