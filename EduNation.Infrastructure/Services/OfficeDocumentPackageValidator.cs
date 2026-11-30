using System.IO.Compression;

namespace EduNation.Infrastructure.Services;

public static class OfficeDocumentPackageValidator
{
    private const int MaxEntries = 2_048;
    private const long MaxExpandedBytes = 60L * 1024 * 1024;

    public static bool IsValid(ReadOnlyMemory<byte> content, string extension)
    {
        if (extension.Equals(".docx", StringComparison.OrdinalIgnoreCase) is false
            && extension.Equals(".xlsx", StringComparison.OrdinalIgnoreCase) is false)
            return false;

        try
        {
            using var stream = new MemoryStream(content.ToArray(), writable: false);
            using var archive = new ZipArchive(stream, ZipArchiveMode.Read, leaveOpen: false);
            if (archive.Entries.Count is 0 or > MaxEntries)
                return false;

            long expandedBytes = 0;
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var entry in archive.Entries)
            {
                var name = entry.FullName;
                if (string.IsNullOrWhiteSpace(name)
                    || name.StartsWith("/", StringComparison.Ordinal)
                    || name.Contains('\\')
                    || name.Contains(':')
                    || name.Split('/').Any(segment => segment is ".." or "."))
                    return false;

                if (!names.Add(name))
                    return false;

                expandedBytes = checked(expandedBytes + entry.Length);
                if (expandedBytes > MaxExpandedBytes)
                    return false;

                if (name.EndsWith("vbaProject.bin", StringComparison.OrdinalIgnoreCase))
                    return false;
            }

            if (!names.Contains("[Content_Types].xml"))
                return false;

            return extension.Equals(".docx", StringComparison.OrdinalIgnoreCase)
                ? names.Contains("word/document.xml")
                : names.Contains("xl/workbook.xml");
        }
        catch (Exception exception) when (exception is InvalidDataException
            or IOException or ArgumentException or OverflowException)
        {
            return false;
        }
    }
}
