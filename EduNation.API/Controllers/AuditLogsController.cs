using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using EduNation.Application.AuditLogs;
namespace EduNation.API.Controllers;
[ApiController]
[Route("api/audit-logs")]
[Authorize(Policy="Permission:audit.read")]
public sealed class AuditLogsController : ControllerBase
{
 private readonly GetAuditLogsUseCase _useCase; public AuditLogsController(GetAuditLogsUseCase useCase)=>_useCase=useCase;
 [HttpGet]
 public async Task<IActionResult> Get([FromQuery]string? entityType,[FromQuery]string? entityId,[FromQuery]int take=50,CancellationToken ct=default)
  =>Ok(await _useCase.ExecuteAsync(entityType,entityId,take,ct));
}
