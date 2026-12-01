using EduNation.Application.Abstractions.Persistence;
using EduNation.Application.Documents;
using EduNation.Infrastructure.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace EduNation.API.Controllers;

[ApiController]
[Route("api/documents")]
[Authorize]
public sealed class InstitutionDocumentsController : ControllerBase
{
    private readonly InstitutionDocumentService _documents;
    private readonly IAuthorizationService _authorization;
    public InstitutionDocumentsController(InstitutionDocumentService documents, IAuthorizationService authorization)
        => (_documents, _authorization) = (documents, authorization);

    [HttpGet]
    [Authorize(Policy = "Permission:documents.read")]
    public async Task<IActionResult> Get([FromQuery] Guid? studentId, [FromQuery] Guid? teacherId,
        [FromQuery] string? category, CancellationToken ct)
        => Ok(await _documents.GetInstitutionDocumentsAsync(studentId, teacherId, category, ct));

    [HttpGet("deleted")]
    [Authorize(Policy = "Permission:documents.manage")]
    public async Task<IActionResult> GetDeleted(CancellationToken ct)
        => Ok(await _documents.GetDeletedAsync(ct));

    [HttpGet("{id:guid}/history")]
    [Authorize(Policy = "Permission:documents.read")]
    public async Task<IActionResult> GetHistory(Guid id, CancellationToken ct)
        => Ok(await _documents.GetHistoryAsync(id, ct));

    [HttpPost("{id:guid}/restore")]
    [Authorize(Policy = "Permission:documents.manage")]
    public async Task<IActionResult> Restore(Guid id, CancellationToken ct)
        => await _documents.RestoreAsync(id, ct) ? NoContent() : NotFound();

    [HttpGet("mine")]
    public async Task<IActionResult> GetMine(CancellationToken ct) => Ok(await _documents.GetMineAsync(ct));

    [HttpPost]
    [EnableRateLimiting("document-upload")]
    [Authorize(Policy = "Permission:documents.manage")]
    [RequestSizeLimit(16 * 1024 * 1024)]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> Upload([FromForm] UploadDocumentForm form, CancellationToken ct)
    {
        if (HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>().IsEnvironment("Demo"))
            return StatusCode(StatusCodes.Status503ServiceUnavailable,
                new { error = "La carga de documentos está deshabilitada en la demostración pública." });

        if (form.File is null || form.File.Length == 0) return BadRequest(new { error = "Selecciona un archivo." });
        await using var stream = new MemoryStream();
        await form.File.CopyToAsync(stream, ct);
        try
        {
            var item = await _documents.UploadAsync(new UploadInstitutionDocumentRequest(
                form.StudentId, form.TeacherId, form.Category, form.File.FileName,
                form.File.ContentType, stream.ToArray()), ct);
            return CreatedAtAction(nameof(Download), new { id = item.Id }, item);
        }
        catch (DocumentMalwareDetectedException ex) { return UnprocessableEntity(new { error = ex.Message }); }
        catch (ArgumentException ex) { return BadRequest(new { error = ex.Message }); }
        catch (IOException) { return StatusCode(StatusCodes.Status503ServiceUnavailable, new { error = "El servicio de análisis de seguridad no está disponible. Inténtalo más tarde." }); }
        catch (KeyNotFoundException ex) { return NotFound(new { error = ex.Message }); }
    }

    [HttpGet("{id:guid}/download")]
    public async Task<IActionResult> Download(Guid id, CancellationToken ct)
    {
        var canRead = await _authorization.AuthorizeAsync(User, null, "Permission:documents.read");
        if (!canRead.Succeeded && !await _documents.CanAccessMineAsync(id, ct)) return Forbid();
        var item = await _documents.DownloadAsync(id, ct);
        if (item is null) return NotFound();
        Response.Headers.CacheControl = "no-store";
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return File(item.Content, item.ContentType, item.FileName);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = "Permission:documents.manage")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
        => await _documents.DeleteAsync(id, ct) ? NoContent() : NotFound();
}

public sealed class UploadDocumentForm
{
    [FromForm(Name = "file")] public IFormFile? File { get; set; }
    [FromForm(Name = "studentId")] public Guid? StudentId { get; set; }
    [FromForm(Name = "teacherId")] public Guid? TeacherId { get; set; }
    [FromForm(Name = "category")] public string Category { get; set; } = string.Empty;
}