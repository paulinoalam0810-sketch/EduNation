using EduNation.Application.Abstractions.Persistence;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace EduNation.Infrastructure.Services;

public sealed class EncryptedLocalInstitutionDocumentStorage : IInstitutionDocumentStorage
{
    private readonly string _root;
    private readonly IDataProtector _protector;

    public EncryptedLocalInstitutionDocumentStorage(
        IConfiguration configuration,
        IDataProtectionProvider protectionProvider,
        IHostEnvironment environment)
    {
        var configured = configuration["Documents:StoragePath"];
        if (environment.IsProduction() && string.IsNullOrWhiteSpace(configured))
            throw new InvalidOperationException("Production requires an explicit Documents:StoragePath outside the application and public web directories.");
        if (environment.IsProduction() && !Path.IsPathRooted(configured!))
            throw new InvalidOperationException("Production Documents:StoragePath must be an absolute path.");

        var configuredPath = string.IsNullOrWhiteSpace(configured)
            ? Path.Combine(environment.ContentRootPath, "App_Data", "document-storage")
            : Path.IsPathRooted(configured)
                ? configured
                : Path.Combine(environment.ContentRootPath, configured);
        _root = Path.GetFullPath(configuredPath);

        var webRoot = Path.GetFullPath(Path.Combine(environment.ContentRootPath, "wwwroot"))
            .TrimEnd(Path.DirectorySeparatorChar);
        var webRootPrefix = webRoot + Path.DirectorySeparatorChar;
        if (IsSameOrChildPath(_root, webRoot, webRootPrefix))
            throw new InvalidOperationException("Document storage must never be located under the public web root.");

        if (environment.IsProduction())
        {
            var contentRoot = Path.GetFullPath(environment.ContentRootPath).TrimEnd(Path.DirectorySeparatorChar);
            var contentRootPrefix = contentRoot + Path.DirectorySeparatorChar;
            if (IsSameOrChildPath(_root, contentRoot, contentRootPrefix))
                throw new InvalidOperationException("Production document storage must be outside the application directory.");
        }

        Directory.CreateDirectory(_root);
        EnsureNotReparsePoint(_root);
        _protector = protectionProvider.CreateProtector("EduNation.InstitutionDocuments.v1");
    }

    public async Task<string> SaveAsync(Guid institutionId, Guid documentId, ReadOnlyMemory<byte> content, CancellationToken cancellationToken)
    {
        if (institutionId == Guid.Empty || documentId == Guid.Empty)
            throw new ArgumentException("Valid storage identifiers are required.");

        var key = $"{institutionId:N}/{documentId:N}.bin";
        var directory = Path.Combine(_root, institutionId.ToString("N"));
        Directory.CreateDirectory(directory);
        EnsureNotReparsePoint(directory);

        var finalPath = Resolve(key);
        var temporaryPath = Path.Combine(directory, $".{documentId:N}.{Guid.NewGuid():N}.tmp");
        var protectedBytes = _protector.Protect(content.ToArray());
        try
        {
            await using (var stream = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write,
                FileShare.None, 64 * 1024, FileOptions.Asynchronous | FileOptions.WriteThrough))
            {
                await stream.WriteAsync(protectedBytes, cancellationToken);
                await stream.FlushAsync(cancellationToken);
            }

            cancellationToken.ThrowIfCancellationRequested();
            File.Move(temporaryPath, finalPath, overwrite: false);
            return key;
        }
        catch
        {
            if (File.Exists(temporaryPath))
                File.Delete(temporaryPath);
            throw;
        }
    }

    public async Task<byte[]> ReadAsync(string storageKey, CancellationToken cancellationToken)
    {
        var path = Resolve(storageKey);
        EnsureNotReparsePoint(Path.GetDirectoryName(path)!);
        EnsureNotReparsePoint(path);
        var protectedBytes = await File.ReadAllBytesAsync(path, cancellationToken);
        return _protector.Unprotect(protectedBytes);
    }

    public Task DeleteAsync(string storageKey, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var path = Resolve(storageKey);
        var directory = Path.GetDirectoryName(path)!;
        if (Directory.Exists(directory))
            EnsureNotReparsePoint(directory);
        if (File.Exists(path))
        {
            EnsureNotReparsePoint(path);
            File.Delete(path);
        }
        return Task.CompletedTask;
    }

    private string Resolve(string key)
    {
        if (string.IsNullOrWhiteSpace(key) || key.Contains("..", StringComparison.Ordinal)
            || Path.IsPathRooted(key) || key.Contains('\\'))
            throw new InvalidOperationException("Invalid document storage key.");
        var path = Path.GetFullPath(Path.Combine(_root, key.Replace('/', Path.DirectorySeparatorChar)));
        var rootPrefix = _root.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        if (!path.StartsWith(rootPrefix, PathComparison))
            throw new InvalidOperationException("Document storage key escaped the configured storage root.");
        return path;
    }

    private static void EnsureNotReparsePoint(string path)
    {
        if (!File.Exists(path) && !Directory.Exists(path))
            return;
        if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
            throw new InvalidOperationException("Document storage cannot read or write through symbolic links or reparse points.");
    }

    private static bool IsSameOrChildPath(string path, string root, string rootPrefix)
        => string.Equals(path, root, PathComparison) || path.StartsWith(rootPrefix, PathComparison);

    private static StringComparison PathComparison
        => OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
}
