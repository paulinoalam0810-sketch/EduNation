using System.Security.Claims;
using System.Security.Cryptography;
using EduNation.Application.Abstractions.Persistence;
using EduNation.Application.Abstractions.Tenancy;
using EduNation.Application.Documents;
using EduNation.Domain.Entities;
using EduNation.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EduNation.Infrastructure.Services;

public sealed class InstitutionDocumentService
{
    public const int MaxFileSize = 15 * 1024 * 1024;
    private static readonly IReadOnlyDictionary<string, string> AllowedTypes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        [".pdf"] = "application/pdf", [".png"] = "image/png", [".jpg"] = "image/jpeg", [".jpeg"] = "image/jpeg",
        [".webp"] = "image/webp", [".docx"] = "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        [".xlsx"] = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", [".csv"] = "text/csv"
    };
    private readonly ApplicationDbContext _db;
    private readonly IInstitutionDocumentStorage _storage;
    private readonly IDocumentMalwareScanner _malwareScanner;
    private readonly ITenantContext _tenant;
    private readonly UserManager<IdentityUser> _users;

    public InstitutionDocumentService(ApplicationDbContext db, IInstitutionDocumentStorage storage,
        IDocumentMalwareScanner malwareScanner, ITenantContext tenant, UserManager<IdentityUser> users)
        => (_db, _storage, _malwareScanner, _tenant, _users) = (db, storage, malwareScanner, tenant, users);

    public async Task<IReadOnlyList<InstitutionDocumentItem>> GetInstitutionDocumentsAsync(
        Guid? studentId, Guid? teacherId, string? category, CancellationToken ct)
    {
        var query = _db.Set<InstitutionDocument>().AsNoTracking().Where(x => x.DeletedAt == null);
        if (studentId.HasValue) query = query.Where(x => x.StudentId == studentId);
        if (teacherId.HasValue) query = query.Where(x => x.TeacherId == teacherId);
        if (!string.IsNullOrWhiteSpace(category)) query = query.Where(x => x.Category == category);
        return await query.OrderByDescending(x => x.CreatedAt).Take(200).Select(x => ToItem(x)).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<InstitutionDocumentItem>> GetMineAsync(CancellationToken ct)
    {
        var user = await _users.FindByIdAsync(_tenant.UserId ?? string.Empty);
        if (user is null || string.IsNullOrWhiteSpace(user.Email)) return [];
        var email = user.Email.Trim().ToLowerInvariant();
        var studentIds = await _db.Students.AsNoTracking().Where(x => x.IsActive && x.Email == email).Select(x => x.Id).ToListAsync(ct);
        var teacherIds = await _db.Teachers.AsNoTracking().Where(x => x.IsActive && x.Email == email).Select(x => x.Id).ToListAsync(ct);
        var guardianIds = await _db.Guardians.AsNoTracking().Where(x => x.IsActive && x.Email == email).Select(x => x.Id).ToListAsync(ct);
        var linkedStudentIds = await _db.StudentGuardians.AsNoTracking()
            .Where(x => guardianIds.Contains(x.GuardianId) && x.IsApproved).Select(x => x.StudentId).ToListAsync(ct);
        var allowedStudentIds = studentIds.Concat(linkedStudentIds).Distinct().ToArray();
        return await _db.Set<InstitutionDocument>().AsNoTracking()
            .Where(x => x.DeletedAt == null && ((x.StudentId.HasValue && allowedStudentIds.Contains(x.StudentId.Value))
                || (x.TeacherId.HasValue && teacherIds.Contains(x.TeacherId.Value))
                || (!x.StudentId.HasValue && !x.TeacherId.HasValue)))
            .OrderByDescending(x => x.CreatedAt).Take(100).Select(x => ToItem(x)).ToListAsync(ct);
    }

    public async Task<bool> CanAccessMineAsync(Guid id, CancellationToken ct)
        => (await GetMineAsync(ct)).Any(x => x.Id == id);

    public async Task<InstitutionDocumentItem> UploadAsync(UploadInstitutionDocumentRequest request, CancellationToken ct)
    {
        var institutionId = RequireTenant();
        var actor = RequireActor();
        ValidateUpload(request);
        await _malwareScanner.ScanAsync(request.Content, ct);
        if (request.StudentId.HasValue && !await _db.Students.AnyAsync(x => x.Id == request.StudentId.Value && x.IsActive, ct))
            throw new KeyNotFoundException("Student not found in the active institution.");
        if (request.TeacherId.HasValue && !await _db.Teachers.AnyAsync(x => x.Id == request.TeacherId.Value && x.IsActive, ct))
            throw new KeyNotFoundException("Teacher not found in the active institution.");

        var safeName = Path.GetFileName(request.FileName.Trim());
        var documentId = Guid.NewGuid();
        var key = await _storage.SaveAsync(institutionId, documentId, request.Content, ct);
        try
        {
            var entity = new InstitutionDocument(documentId, institutionId, request.StudentId, request.TeacherId,
                request.Category, safeName, request.ContentType, request.Content.Length,
                Convert.ToHexString(SHA256.HashData(request.Content)), key, actor);
            _db.Add(entity);
            _db.Add(new InstitutionDocumentAccessLog(institutionId, entity.Id, actor, "Uploaded"));
            await _db.SaveChangesAsync(ct);
            return ToItem(entity);
        }
        catch
        {
            await _storage.DeleteAsync(key, CancellationToken.None);
            throw;
        }
    }

    public async Task<DocumentDownload?> DownloadAsync(Guid id, CancellationToken ct)
    {
        var document = await _db.Set<InstitutionDocument>().SingleOrDefaultAsync(x => x.Id == id && x.DeletedAt == null, ct);
        if (document is null) return null;
        var content = await _storage.ReadAsync(document.StorageKey, ct);
        if (!CryptographicOperations.FixedTimeEquals(SHA256.HashData(content), Convert.FromHexString(document.Sha256)))
            throw new InvalidDataException("Document integrity validation failed.");
        _db.Add(new InstitutionDocumentAccessLog(RequireTenant(), document.Id, RequireActor(), "Downloaded"));
        await _db.SaveChangesAsync(ct);
        return new DocumentDownload(content, document.OriginalFileName, document.ContentType);
    }

    public async Task<IReadOnlyList<InstitutionDocumentItem>> GetDeletedAsync(CancellationToken ct)
        => await _db.Set<InstitutionDocument>().AsNoTracking().Where(x => x.DeletedAt != null)
            .OrderByDescending(x => x.DeletedAt).Take(200).Select(x => ToItem(x)).ToListAsync(ct);

    public async Task<IReadOnlyList<InstitutionDocumentAuditItem>> GetHistoryAsync(Guid id, CancellationToken ct)
    {
        var exists = await _db.Set<InstitutionDocument>().AnyAsync(x => x.Id == id, ct);
        if (!exists) return [];
        return await _db.Set<InstitutionDocumentAccessLog>().AsNoTracking()
            .Where(x => x.DocumentId == id).OrderByDescending(x => x.OccurredAt)
            .Select(x => new InstitutionDocumentAuditItem(x.Id, x.Action, x.ActorUserId, x.OccurredAt)).ToListAsync(ct);
    }

    public async Task<bool> RestoreAsync(Guid id, CancellationToken ct)
    {
        var document = await _db.Set<InstitutionDocument>().SingleOrDefaultAsync(x => x.Id == id && x.DeletedAt != null, ct);
        if (document is null) return false;
        document.Restore();
        _db.Add(new InstitutionDocumentAccessLog(RequireTenant(), document.Id, RequireActor(), "Restored"));
        await _db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken ct)
    {
        var document = await _db.Set<InstitutionDocument>().SingleOrDefaultAsync(x => x.Id == id && x.DeletedAt == null, ct);
        if (document is null) return false;
        document.SoftDelete(RequireActor());
        _db.Add(new InstitutionDocumentAccessLog(RequireTenant(), document.Id, RequireActor(), "Deleted"));
        await _db.SaveChangesAsync(ct);
        return true;
    }

    private static void ValidateUpload(UploadInstitutionDocumentRequest request)
    {
        if (request.Content is null || request.Content.Length == 0 || request.Content.Length > MaxFileSize)
            throw new ArgumentException("El archivo debe tener contenido y no superar 15 MB.");
        var extension = Path.GetExtension(request.FileName ?? string.Empty);
        if (!AllowedTypes.TryGetValue(extension, out var expectedType)
            || !string.Equals(expectedType, request.ContentType, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Tipo de archivo no permitido. Usa PDF, PNG, JPG, WEBP, DOCX, XLSX o CSV.");
        if (!HasExpectedSignature(extension, request.Content))
            throw new ArgumentException("El contenido del archivo no coincide con su extensión.");
        if (string.IsNullOrWhiteSpace(request.Category) || request.Category.Trim().Length > 60)
            throw new ArgumentException("La categoría es obligatoria y no puede superar 60 caracteres.");
    }

    private static bool HasExpectedSignature(string extension, byte[] content)
        => extension.ToLowerInvariant() switch
        {
            ".pdf" => content.AsSpan().StartsWith("%PDF-"u8),
            ".png" => content.AsSpan().StartsWith(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }),
            ".jpg" or ".jpeg" => content.Length >= 3 && content[0] == 0xFF && content[1] == 0xD8 && content[2] == 0xFF,
            ".webp" => content.Length >= 12 && content.AsSpan(0, 4).SequenceEqual("RIFF"u8) && content.AsSpan(8, 4).SequenceEqual("WEBP"u8),
            ".docx" or ".xlsx" => OfficeDocumentPackageValidator.IsValid(content, extension),
            ".csv" => !content.AsSpan().Contains((byte)0) && !content.Any(x => x < 9 || x is > 13 and < 32),
            _ => false
        };

    private Guid RequireTenant() => _tenant.InstitutionId is Guid id && id != Guid.Empty
        ? id : throw new InvalidOperationException("An active institution is required.");
    private string RequireActor() => !string.IsNullOrWhiteSpace(_tenant.UserId)
        ? _tenant.UserId : throw new InvalidOperationException("An authenticated user is required.");
    private static InstitutionDocumentItem ToItem(InstitutionDocument x)
        => new(x.Id, x.StudentId, x.TeacherId, x.Category, x.OriginalFileName, x.ContentType, x.Length, x.CreatedAt);
}
