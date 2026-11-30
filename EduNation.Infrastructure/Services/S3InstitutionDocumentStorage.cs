using Amazon.S3;
using Amazon.S3.Model;
using System.Text.RegularExpressions;
using EduNation.Application.Abstractions.Persistence;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Configuration;

namespace EduNation.Infrastructure.Services;

public sealed class S3InstitutionDocumentStorage : IInstitutionDocumentStorage
{
    private static readonly Regex ValidKey = new(@"^[0-9a-f]{32}/[0-9a-f]{32}\.bin$", RegexOptions.Compiled | RegexOptions.CultureInvariant);
    private readonly IAmazonS3 _client;
    private readonly string _bucket;
    private readonly IDataProtector _protector;

    public S3InstitutionDocumentStorage(IAmazonS3 client, IConfiguration configuration,
        IDataProtectionProvider protectionProvider)
    {
        _client = client;
        _bucket = configuration["Documents:S3:Bucket"]
            ?? throw new InvalidOperationException("Documents:S3:Bucket is required.");
        _protector = protectionProvider.CreateProtector("EduNation.InstitutionDocuments.v1");
    }

    public async Task<string> SaveAsync(Guid institutionId, Guid documentId, ReadOnlyMemory<byte> content, CancellationToken cancellationToken)
    {
        if (institutionId == Guid.Empty || documentId == Guid.Empty)
            throw new ArgumentException("Valid storage identifiers are required.");

        var key = $"{institutionId:N}/{documentId:N}.bin";
        var protectedBytes = _protector.Protect(content.ToArray());
        await using var input = new MemoryStream(protectedBytes, writable: false);
        await _client.PutObjectAsync(new PutObjectRequest
        {
            BucketName = _bucket,
            Key = key,
            InputStream = input,
            AutoCloseStream = false,
            ContentType = "application/octet-stream"
        }, cancellationToken);
        return key;
    }

    public async Task<byte[]> ReadAsync(string storageKey, CancellationToken cancellationToken)
    {
        ValidateKey(storageKey);
        using var response = await _client.GetObjectAsync(_bucket, storageKey, cancellationToken);
        await using var output = new MemoryStream();
        await response.ResponseStream.CopyToAsync(output, cancellationToken);
        return _protector.Unprotect(output.ToArray());
    }

    public async Task DeleteAsync(string storageKey, CancellationToken cancellationToken)
    {
        ValidateKey(storageKey);
        await _client.DeleteObjectAsync(_bucket, storageKey, cancellationToken);
    }

    private static void ValidateKey(string key)
    {
        if (string.IsNullOrWhiteSpace(key) || !ValidKey.IsMatch(key))
            throw new InvalidOperationException("Invalid document storage key.");
    }
}
