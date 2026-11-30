using EduNation.Domain.Entities;

namespace EduNation.Application.Tests;

public sealed class InstitutionDocumentTests
{
    [Fact]
    public void Constructor_PreservesInstitutionAndOwnerScope()
    {
        var id = Guid.NewGuid();
        var institutionId = Guid.NewGuid();
        var studentId = Guid.NewGuid();

        var document = new InstitutionDocument(id, institutionId, studentId, null,
            "Identity", "identity.pdf", "application/pdf", 128, new string('A', 64),
            $"{institutionId:N}/{id:N}.bin", "uploader-1");

        Assert.Equal(id, document.Id);
        Assert.Equal(institutionId, document.InstitutionId);
        Assert.Equal(studentId, document.StudentId);
        Assert.Null(document.TeacherId);
        Assert.Null(document.DeletedAt);
    }

    [Fact]
    public void Constructor_AllowsInstitutionLevelDocumentWithoutOwner()
    {
        var institutionId = Guid.NewGuid();
        var id = Guid.NewGuid();

        var document = new InstitutionDocument(id, institutionId, null, null,
            "Circular", "circular.pdf", "application/pdf", 128, new string('B', 64),
            $"{institutionId:N}/{id:N}.bin", "uploader-1");

        Assert.Null(document.StudentId);
        Assert.Null(document.TeacherId);
    }

    [Fact]
    public void Constructor_RejectsCrossOwnerAssignment()
    {
        Assert.Throws<ArgumentException>(() => new InstitutionDocument(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            "Identity", "identity.pdf", "application/pdf", 128, new string('C', 64),
            "storage-key", "uploader-1"));
    }

    [Fact]
    public void SoftDelete_IsIdempotentAndRecordsActor()
    {
        var document = new InstitutionDocument(Guid.NewGuid(), Guid.NewGuid(), null, null,
            "Circular", "circular.pdf", "application/pdf", 128, new string('D', 64),
            "storage-key", "uploader-1");

        document.SoftDelete("admin-1");
        var firstDeletedAt = document.DeletedAt;
        document.SoftDelete("admin-2");

        Assert.Equal(firstDeletedAt, document.DeletedAt);
        Assert.Equal("admin-1", document.DeletedByUserId);
    }

    [Fact]
    public void Constructor_RejectsFilesOverFifteenMegabytes()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new InstitutionDocument(
            Guid.NewGuid(), Guid.NewGuid(), null, null, "Circular", "large.pdf",
            "application/pdf", 15 * 1024 * 1024 + 1, new string('E', 64),
            "storage-key", "uploader-1"));
    }
}