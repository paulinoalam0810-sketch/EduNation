namespace EduNation.Application.Abstractions.Persistence;

public interface IInstitutionDocumentStorage
{
    Task<string> SaveAsync(Guid institutionId, Guid documentId, ReadOnlyMemory<byte> encryptedContent, CancellationToken cancellationToken);
    Task<byte[]> ReadAsync(string storageKey, CancellationToken cancellationToken);
    Task DeleteAsync(string storageKey, CancellationToken cancellationToken);
}