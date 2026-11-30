namespace EduNation.Domain.Entities;

public sealed class InstitutionDocument
{
    public Guid Id { get; private set; }
    public Guid InstitutionId { get; private set; }
    public Guid? StudentId { get; private set; }
    public Guid? TeacherId { get; private set; }
    public string Category { get; private set; } = string.Empty;
    public string OriginalFileName { get; private set; } = string.Empty;
    public string ContentType { get; private set; } = string.Empty;
    public long Length { get; private set; }
    public string Sha256 { get; private set; } = string.Empty;
    public string StorageKey { get; private set; } = string.Empty;
    public string UploadedByUserId { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? DeletedAt { get; private set; }
    public string? DeletedByUserId { get; private set; }
    public bool IsDeleted => DeletedAt.HasValue;

    private InstitutionDocument() { }

    public InstitutionDocument(Guid id, Guid institutionId, Guid? studentId, Guid? teacherId, string category,
        string originalFileName, string contentType, long length, string sha256, string storageKey, string uploadedByUserId)
    {
        if (id == Guid.Empty || institutionId == Guid.Empty) throw new ArgumentException("Document and institution ids are required.");
        if (studentId.HasValue && teacherId.HasValue) throw new ArgumentException("A document cannot belong to both a student and a teacher.");
        if (string.IsNullOrWhiteSpace(category) || category.Trim().Length > 60) throw new ArgumentException("A valid document category is required.", nameof(category));
        if (string.IsNullOrWhiteSpace(originalFileName) || originalFileName.Length > 255) throw new ArgumentException("A valid file name is required.", nameof(originalFileName));
        if (string.IsNullOrWhiteSpace(contentType) || contentType.Length > 120) throw new ArgumentException("A valid content type is required.", nameof(contentType));
        if (length <= 0 || length > 15 * 1024 * 1024) throw new ArgumentOutOfRangeException(nameof(length));
        if (string.IsNullOrWhiteSpace(sha256) || sha256.Length != 64) throw new ArgumentException("A SHA-256 hash is required.", nameof(sha256));
        if (string.IsNullOrWhiteSpace(storageKey) || storageKey.Length > 300) throw new ArgumentException("A valid storage key is required.", nameof(storageKey));
        if (string.IsNullOrWhiteSpace(uploadedByUserId) || uploadedByUserId.Length > 450) throw new ArgumentException("Uploader is required.", nameof(uploadedByUserId));
        Id = id;
        InstitutionId = institutionId;
        StudentId = studentId;
        TeacherId = teacherId;
        Category = category.Trim();
        OriginalFileName = originalFileName;
        ContentType = contentType;
        Length = length;
        Sha256 = sha256;
        StorageKey = storageKey;
        UploadedByUserId = uploadedByUserId;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public void Restore()
    {
        DeletedAt = null;
        DeletedByUserId = null;
    }

    public void SoftDelete(string actorUserId)
    {
        if (string.IsNullOrWhiteSpace(actorUserId)) throw new ArgumentException("Actor is required.", nameof(actorUserId));
        DeletedAt ??= DateTimeOffset.UtcNow;
        DeletedByUserId ??= actorUserId;
    }
}

public sealed class InstitutionDocumentAccessLog
{
    public Guid Id { get; private set; }
    public Guid InstitutionId { get; private set; }
    public Guid DocumentId { get; private set; }
    public string ActorUserId { get; private set; } = string.Empty;
    public string Action { get; private set; } = string.Empty;
    public DateTimeOffset OccurredAt { get; private set; }
    private InstitutionDocumentAccessLog() { }
    public InstitutionDocumentAccessLog(Guid institutionId, Guid documentId, string actorUserId, string action)
    {
        if (institutionId == Guid.Empty || documentId == Guid.Empty) throw new ArgumentException("Institution and document are required.");
        if (string.IsNullOrWhiteSpace(actorUserId) || actorUserId.Length > 450) throw new ArgumentException("Actor is required.");
        if (string.IsNullOrWhiteSpace(action) || action.Length > 30) throw new ArgumentException("Action is required.");
        Id = Guid.NewGuid();
        InstitutionId = institutionId;
        DocumentId = documentId;
        ActorUserId = actorUserId;
        Action = action;
        OccurredAt = DateTimeOffset.UtcNow;
    }
}