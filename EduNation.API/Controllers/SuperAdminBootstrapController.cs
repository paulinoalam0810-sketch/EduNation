using EduNation.Application.Abstractions.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace EduNation.API.Controllers;

[ApiController]
[Route("api/bootstrap/superadmin")]
[EnableRateLimiting("bootstrap")]
public sealed class SuperAdminBootstrapController : ControllerBase
{
    private readonly ISuperAdminBootstrapService _bootstrap;
    private readonly IConfiguration _configuration;

    public SuperAdminBootstrapController(
        ISuperAdminBootstrapService bootstrap, IConfiguration configuration)
    {
        _bootstrap = bootstrap;
        _configuration = configuration;
    }

    [HttpPost]
    [AllowAnonymous]
    public async Task<IActionResult> Bootstrap(
        [FromBody] BootstrapSuperAdminRequest request, CancellationToken cancellationToken)
    {
        var result = await _bootstrap.BootstrapAsync(
            _configuration["Security:SuperAdminBootstrapKey"], request?.BootstrapKey,
            request?.Email, request?.Password, cancellationToken);

        return result.Status switch
        {
            SuperAdminBootstrapStatus.Created => Created(
                "/api/auth/login", new { result.UserId, result.Email, mfaRequired = true }),
            SuperAdminBootstrapStatus.Disabled => NotFound(),
            SuperAdminBootstrapStatus.Unauthorized => Unauthorized(),
            SuperAdminBootstrapStatus.InvalidRequest => BadRequest(),
            SuperAdminBootstrapStatus.Conflict => Conflict(new
            {
                error = "A SuperAdmin already exists or an account already exists for this email. Bootstrap is permanently closed."
            }),
            SuperAdminBootstrapStatus.Failed => BadRequest(
                result.Errors?.Select(error => new { error.Code, error.Description })),
            _ => StatusCode(StatusCodes.Status500InternalServerError)
        };
    }

    public sealed record BootstrapSuperAdminRequest(string BootstrapKey, string Email, string Password);
}
