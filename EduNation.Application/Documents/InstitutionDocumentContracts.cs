namespace EduNation.Application.Documents;

public sealed record InstitutionDocumentItem(
    Guid Id, Guid? StudentId, Guid? TeacherId, string Category, string FileName,
    string ContentType, long Length, DateTimeOffset CreatedAt);

public sealed record UploadInstitutionDocumentRequest(
    Guid? StudentId, Guid? TeacherId, string Category, string FileName, string ContentType, byte[] Content);

public sealed record DocumentDownload(byte[] Content, string FileName, string ContentType);
public sealed record InstitutionDocumentAuditItem(Guid Id, string Action, string ActorUserId, DateTimeOffset OccurredAt);
