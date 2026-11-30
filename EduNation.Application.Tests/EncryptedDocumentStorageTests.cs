using EduNation.Infrastructure.Services;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Moq;

namespace EduNation.Application.Tests;

public sealed class EncryptedDocumentStorageTests
{
    [Fact]
    public async Task SaveAndRead_EncryptsContentAtRestAndRestoresOriginalBytes()
    {
        var root = Path.Combine(Path.GetTempPath(), "EduNation-DocumentStorageTests", Guid.NewGuid().ToString("N"));
        var storageRoot = Path.Combine(root, "storage");
        var keysRoot = Path.Combine(root, "keys");
        Directory.CreateDirectory(keysRoot);
        try
        {
            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Documents:StoragePath"] = storageRoot
                }).Build();
            var environment = new Mock<IHostEnvironment>();
            environment.SetupGet(x => x.ContentRootPath).Returns(root);
            environment.SetupGet(x => x.EnvironmentName).Returns(Environments.Development);
            var protectionProvider = DataProtectionProvider.Create(new DirectoryInfo(keysRoot));
            var storage = new EncryptedLocalInstitutionDocumentStorage(
                configuration, protectionProvider, environment.Object);

            var institutionId = Guid.NewGuid();
            var documentId = Guid.NewGuid();
            var original = System.Text.Encoding.UTF8.GetBytes("private student document payload");
            var key = await storage.SaveAsync(institutionId, documentId, original, CancellationToken.None);
            var storedPath = Path.Combine(storageRoot, key.Replace('/', Path.DirectorySeparatorChar));
            var storedBytes = await File.ReadAllBytesAsync(storedPath);
            var restored = await storage.ReadAsync(key, CancellationToken.None);

            Assert.NotEqual(original, storedBytes);
            Assert.Equal(original, restored);
            await storage.DeleteAsync(key, CancellationToken.None);
            Assert.False(File.Exists(storedPath));
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task SaveAsync_DoesNotOverwriteAnExistingDocumentKey()
    {
        var root = Path.Combine(Path.GetTempPath(), "EduNation-DocumentStorageTests", Guid.NewGuid().ToString("N"));
        var storageRoot = Path.Combine(root, "storage");
        var keysRoot = Path.Combine(root, "keys");
        Directory.CreateDirectory(keysRoot);
        try
        {
            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?> { ["Documents:StoragePath"] = storageRoot }).Build();
            var environment = new Mock<IHostEnvironment>();
            environment.SetupGet(x => x.ContentRootPath).Returns(root);
            environment.SetupGet(x => x.EnvironmentName).Returns(Environments.Development);
            var storage = new EncryptedLocalInstitutionDocumentStorage(
                configuration, DataProtectionProvider.Create(new DirectoryInfo(keysRoot)), environment.Object);
            var institutionId = Guid.NewGuid();
            var documentId = Guid.NewGuid();
            var original = System.Text.Encoding.UTF8.GetBytes("original private content");

            var key = await storage.SaveAsync(institutionId, documentId, original, CancellationToken.None);
            await Assert.ThrowsAsync<IOException>(() => storage.SaveAsync(
                institutionId, documentId, System.Text.Encoding.UTF8.GetBytes("replacement"), CancellationToken.None));

            Assert.Equal(original, await storage.ReadAsync(key, CancellationToken.None));
            Assert.Empty(Directory.GetFiles(Path.Combine(storageRoot, institutionId.ToString("N")), "*.tmp"));
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task ReadAsync_RejectsPathTraversalKeys()
    {
        var root = Path.Combine(Path.GetTempPath(), "EduNation-DocumentStorageTests", Guid.NewGuid().ToString("N"));
        var storageRoot = Path.Combine(root, "storage");
        var keysRoot = Path.Combine(root, "keys");
        Directory.CreateDirectory(keysRoot);
        try
        {
            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?> { ["Documents:StoragePath"] = storageRoot }).Build();
            var environment = new Mock<IHostEnvironment>();
            environment.SetupGet(x => x.ContentRootPath).Returns(root);
            environment.SetupGet(x => x.EnvironmentName).Returns(Environments.Development);
            var storage = new EncryptedLocalInstitutionDocumentStorage(
                configuration, DataProtectionProvider.Create(new DirectoryInfo(keysRoot)), environment.Object);

            await Assert.ThrowsAsync<InvalidOperationException>(() => storage.ReadAsync("../outside.bin", CancellationToken.None));
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
        }
    }}