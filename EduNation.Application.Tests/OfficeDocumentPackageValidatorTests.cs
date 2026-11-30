using System.IO.Compression;
using System.Text;
using EduNation.Infrastructure.Services;

namespace EduNation.Application.Tests;

public sealed class OfficeDocumentPackageValidatorTests
{
    [Theory]
    [InlineData(".docx", "word/document.xml")]
    [InlineData(".xlsx", "xl/workbook.xml")]
    public void IsValid_AcceptsWellFormedOfficeOpenXmlPackages(string extension, string requiredEntry)
    {
        var content = CreatePackage(requiredEntry);
        Assert.True(OfficeDocumentPackageValidator.IsValid(content, extension));
    }

    [Theory]
    [InlineData(".docx", "xl/workbook.xml")]
    [InlineData(".xlsx", "word/document.xml")]
    public void IsValid_RejectsPackageOfWrongDocumentType(string extension, string entry)
        => Assert.False(OfficeDocumentPackageValidator.IsValid(CreatePackage(entry), extension));

    [Theory]
    [InlineData(".docx")]
    [InlineData(".xlsx")]
    public void IsValid_RejectsFakeZipHeader(string extension)
        => Assert.False(OfficeDocumentPackageValidator.IsValid(new byte[] { 0x50, 0x4B, 0x03, 0x04, 1, 2, 3 }, extension));

    [Fact]
    public void IsValid_RejectsMacroEnabledPackage()
        => Assert.False(OfficeDocumentPackageValidator.IsValid(
            CreatePackage("word/document.xml", "word/vbaProject.bin"), ".docx"));

    [Fact]
    public void IsValid_RejectsUnsafeArchivePaths()
        => Assert.False(OfficeDocumentPackageValidator.IsValid(
            CreatePackage("word/document.xml", "../outside.txt"), ".docx"));

    private static byte[] CreatePackage(params string[] extraEntries)
    {
        using var stream = new MemoryStream();
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            AddEntry(archive, "[Content_Types].xml", "<Types />");
            foreach (var entry in extraEntries)
                AddEntry(archive, entry, "test");
        }
        return stream.ToArray();
    }

    private static void AddEntry(ZipArchive archive, string name, string value)
    {
        using var writer = new StreamWriter(archive.CreateEntry(name).Open(), Encoding.UTF8);
        writer.Write(value);
    }
}
