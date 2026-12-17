using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using EduNation.API.Security;
using EduNation.API.Services;
using EduNation.Application.Abstractions.Persistence;
using EduNation.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.Tokens;

namespace EduNation.API.Controllers;

[ApiController]
[Route("api/auth")]
[Authorize]
public sealed class AuthController : ControllerBase
{
    private readonly UserManager<IdentityUser> _userManager;
    private readonly IConfiguration _configuration;
    private readonly IAuthPersistenceRepository _authRepository;
    private readonly RefreshTokenService _refreshTokens;
    private readonly EduNation.Application.Abstractions.Persistence.IEmailSender _emailSender;
    private readonly IOptionsMonitor<JwtBearerOptions> _jwtBearerOptions;
    private readonly IWebHostEnvironment _environment;

    private const string DevelopmentRefreshCookieName = "EduNation.RefreshToken";
    private const string ProductionRefreshCookieName = "__Secure-EduNation.RefreshToken";

    public AuthController(
        UserManager<IdentityUser> userManager,
        IConfiguration configuration,
        IAuthPersistenceRepository authRepository,
        RefreshTokenService refreshTokens,
        EduNation.Application.Abstractions.Persistence.IEmailSender emailSender,
        IOptionsMonitor<JwtBearerOptions> jwtBearerOptions,
        IWebHostEnvironment environment)
    {
        _userManager = userManager;
        _configuration = configuration;
        _authRepository = authRepository;
        _refreshTokens = refreshTokens;
        _emailSender = emailSender;
        _jwtBearerOptions = jwtBearerOptions;
        _environment = environment;
    }

    [HttpPost("register")]
    [EnableRateLimiting("auth")]
    [AllowAnonymous]
    public IActionResult Register()
        => StatusCode(StatusCodes.Status410Gone, new { error = "Public registration is disabled. An invitation is required to create an EduNation account." });

    [HttpPost("mfa/setup")]
    [EnableRateLimiting("auth")]
    [AllowAnonymous]
    public async Task<IActionResult> SetupMfa([FromBody] MfaSetupRequest request)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
            return BadRequest();

        var user = await _userManager.FindByEmailAsync(request.Email.Trim());
        if (user is null || !IsAllowedLoginAccount(user) || !await HasValidPasswordWithLockoutAsync(user, request.Password))
            return Unauthorized();

        var isSuperAdmin = await _userManager.IsInRoleAsync(user, "SuperAdmin");
        var hasInstitutionScope = Guid.TryParse(Request.Headers["X-Institution-Id"], out var institutionId)
            && institutionId != Guid.Empty;
        var hasInstitutionSensitivePermissions = hasInstitutionScope
            && await _authRepository.HasSensitiveInstitutionPermissionsAsync(
                user.Id, institutionId, HttpContext.RequestAborted);
        var isTeacherAccount = hasInstitutionScope
            && await _authRepository.IsTeacherAccountAsync(
                user.Id, institutionId, HttpContext.RequestAborted);
        // Teachers may enroll MFA for their own account after a platform-admin reset.
        // This does not grant any additional institutional permissions.
        if (!isSuperAdmin && !hasInstitutionSensitivePermissions && !isTeacherAccount) return Forbid();
        if (user.TwoFactorEnabled) return Conflict(new { error = "MFA is already enabled." });

        await _userManager.ResetAuthenticatorKeyAsync(user);
        var key = await _userManager.GetAuthenticatorKeyAsync(user);
        if (string.IsNullOrWhiteSpace(key)) return Problem("Could not initialize the authenticator key.");

        var issuer = _configuration["Jwt:Issuer"] ?? "EduNation";
        var label = Uri.EscapeDataString($"{issuer}:{user.Email}");
        var encodedIssuer = Uri.EscapeDataString(issuer);
        var authenticatorUri = $"otpauth://totp/{label}?secret={key}&issuer={encodedIssuer}&digits=6";

        return Ok(new { sharedKey = key, authenticatorUri });
    }

    [HttpPost("mfa/enable")]
    [EnableRateLimiting("auth")]
    [AllowAnonymous]
    public async Task<IActionResult> EnableMfa([FromBody] MfaEnableRequest request)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.Email)
            || string.IsNullOrWhiteSpace(request.Password) || string.IsNullOrWhiteSpace(request.Code))
            return BadRequest();

        var user = await _userManager.FindByEmailAsync(request.Email.Trim());
        if (user is null || !IsAllowedLoginAccount(user) || !await HasValidPasswordWithLockoutAsync(user, request.Password))
            return Unauthorized();
        if (user.TwoFactorEnabled)
            return Conflict(new { error = "MFA is already enabled. Use the recovery-code management endpoint." });

        var validCode = await _userManager.VerifyTwoFactorTokenAsync(
            user, _userManager.Options.Tokens.AuthenticatorTokenProvider, request.Code);
        if (!validCode)
        {
            await _userManager.AccessFailedAsync(user);
            return BadRequest(new { error = "Authenticator code is invalid." });
        }

        var result = await _userManager.SetTwoFactorEnabledAsync(user, true);
        if (!result.Succeeded) return BadRequest(result.Errors.Select(error => new { error.Code, error.Description }));

        // Sessions created before MFA enrollment cannot be treated as MFA-verified sessions.
        await _userManager.UpdateSecurityStampAsync(user);
        await _refreshTokens.RevokeAllAsync(user.Id, HttpContext.RequestAborted);
        await RevokeSuperAdminGrantsAsync(user.Id, "MFA was enabled for this account.", HttpContext.RequestAborted);
        await _userManager.ResetAccessFailedCountAsync(user);
        var recoveryCodes = await _userManager.GenerateNewTwoFactorRecoveryCodesAsync(user, 10);
        return Ok(new { recoveryCodes });
    }

    [HttpPost("mfa/recovery-codes")]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> RegenerateMfaRecoveryCodes([FromBody] MfaRecoveryCodesRequest request)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.AuthenticatorCode)) return BadRequest();
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var user = string.IsNullOrWhiteSpace(userId) ? null : await _userManager.FindByIdAsync(userId);
        if (user is null || !user.TwoFactorEnabled) return Unauthorized();
        if (await _userManager.IsLockedOutAsync(user)) return Unauthorized();

        var validCode = await _userManager.VerifyTwoFactorTokenAsync(
            user, _userManager.Options.Tokens.AuthenticatorTokenProvider, request.AuthenticatorCode);
        if (!validCode)
        {
            await _userManager.AccessFailedAsync(user);
            return Unauthorized();
        }

        await _userManager.ResetAccessFailedCountAsync(user);
        var recoveryCodes = await _userManager.GenerateNewTwoFactorRecoveryCodesAsync(user, 10);
        return Ok(new { recoveryCodes });
    }

    [HttpPost("email/resend-confirmation")]
    [EnableRateLimiting("auth")]
    [AllowAnonymous]
    public async Task<IActionResult> ResendEmailConfirmation(
        [FromBody] EmailRequest request, CancellationToken cancellationToken)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.Email)) return BadRequest();
        var user = await _userManager.FindByEmailAsync(request.Email.Trim());
        if (user is null || user.EmailConfirmed) return Ok(new { message = "If the account requires confirmation, instructions will be sent." });

        var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
        var baseUrl = _configuration["App:PublicBaseUrl"];
        if (!string.IsNullOrWhiteSpace(baseUrl))
        {
            var link = $"{baseUrl.TrimEnd('/')}/confirm-email#userId={Uri.EscapeDataString(user.Id)}&token={Uri.EscapeDataString(token)}";
            await _emailSender.SendAsync(user.Email!, "Confirm your EduNation account",
                    $"<p>Confirm your EduNation account:</p><p><a href=\"{System.Net.WebUtility.HtmlEncode(link)}\">Confirm email</a></p>",
                    cancellationToken);
        }

        return Ok(new { message = "If the account requires confirmation, instructions will be sent." });
    }

    [HttpPost("email/confirm")]
    [EnableRateLimiting("auth")]
    [AllowAnonymous]
    public async Task<IActionResult> ConfirmEmail(
        [FromBody] ConfirmEmailRequest request)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.UserId) || string.IsNullOrWhiteSpace(request.Token))
            return BadRequest();
        var user = await _userManager.FindByIdAsync(request.UserId);
        if (user is null) return BadRequest(new { error = "Confirmation link is invalid or expired." });
        var result = await _userManager.ConfirmEmailAsync(user, request.Token);
        return result.Succeeded
            ? NoContent()
            : BadRequest(new { error = "Confirmation link is invalid or expired." });
    }

    [HttpPost("password/forgot")]
    [EnableRateLimiting("auth")]
    [AllowAnonymous]
    public async Task<IActionResult> ForgotPassword(
        [FromBody] EmailRequest request, CancellationToken cancellationToken)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.Email)) return BadRequest();
        var user = await _userManager.FindByEmailAsync(request.Email.Trim());
        if (user is null || !user.EmailConfirmed)
            return Ok(new { message = "If the account exists, password reset instructions will be sent." });

        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
        var baseUrl = _configuration["App:PublicBaseUrl"];
        if (!string.IsNullOrWhiteSpace(baseUrl))
        {
            var link = $"{baseUrl.TrimEnd('/')}/reset-password#email={Uri.EscapeDataString(user.Email!)}&token={Uri.EscapeDataString(token)}";
            await _emailSender.SendAsync(user.Email!, "Reset your EduNation password",
                    $"<p>Use this secure link to reset your EduNation password:</p><p><a href=\"{System.Net.WebUtility.HtmlEncode(link)}\">Reset password</a></p>",
                    cancellationToken);
        }

        return Ok(new { message = "If the account exists, password reset instructions will be sent." });
    }

    [HttpPost("password/reset")]
    [EnableRateLimiting("auth")]
    [AllowAnonymous]
    public async Task<IActionResult> ResetPassword(
        [FromBody] ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.Email)
            || string.IsNullOrWhiteSpace(request.Token) || string.IsNullOrWhiteSpace(request.NewPassword))
            return BadRequest();

        var user = await _userManager.FindByEmailAsync(request.Email.Trim());
        if (user is null) return BadRequest(new { error = "Password reset link is invalid or expired." });

        var result = await _userManager.ResetPasswordAsync(user, request.Token, request.NewPassword);
        if (!result.Succeeded)
            return BadRequest(result.Errors.Select(error => new { error.Code, error.Description }));

        await _userManager.UpdateSecurityStampAsync(user);
        await _refreshTokens.RevokeAllAsync(user.Id, cancellationToken);
        await RevokeSuperAdminGrantsAsync(user.Id, "SuperAdmin password was reset.", cancellationToken);
        return NoContent();
    }

    [HttpPost("password/change")]
    [EnableRateLimiting("auth")]
    public async Task<IActionResult> ChangePassword(
        [FromBody] ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.CurrentPassword)
            || string.IsNullOrWhiteSpace(request.NewPassword)) return BadRequest();

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var user = string.IsNullOrWhiteSpace(userId) ? null : await _userManager.FindByIdAsync(userId);
        if (user is null) return Unauthorized();

        var result = await _userManager.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        if (!result.Succeeded)
            return BadRequest(result.Errors.Select(error => new { error.Code, error.Description }));

        await _userManager.UpdateSecurityStampAsync(user);
        await _refreshTokens.RevokeAllAsync(user.Id, cancellationToken);
        await RevokeSuperAdminGrantsAsync(user.Id, "SuperAdmin password was changed.", cancellationToken);
        return NoContent();
    }

    [HttpPost("login")]
    [EnableRateLimiting("auth")]
    [AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken cancellationToken)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
            return BadRequest();

        var user = await _userManager.FindByEmailAsync(request.Email.Trim());
        if (user is null || !user.EmailConfirmed || !IsAllowedLoginAccount(user)) return Unauthorized();

        if (!await HasValidPasswordWithLockoutAsync(user, request.Password)) return Unauthorized();

        var globalRoles = await _userManager.GetRolesAsync(user);
        var isSuperAdmin = globalRoles.Contains("SuperAdmin", StringComparer.Ordinal);
        var memberships = await GetActiveMemberships(user.Id, cancellationToken);

        Guid? requestedInstitutionId = request.InstitutionId;
        if (!requestedInstitutionId.HasValue
            && Guid.TryParse(Request.Headers["X-Institution-Id"], out var headerInstitutionId))
            requestedInstitutionId = headerInstitutionId;

        if (isSuperAdmin && !requestedInstitutionId.HasValue)
        {
            var mfaResult = await ValidateLoginMfaAsync(user, request);
            if (mfaResult is not null) return mfaResult;
            return await CreateSession(user, null, ["SuperAdmin"], true, cancellationToken);
        }

        if (requestedInstitutionId.HasValue)
        {
            if (!Guid.TryParse(Request.Headers["X-Institution-Id"], out var loginScope)
                || loginScope != requestedInstitutionId.Value) return BadRequest();

            var selected = memberships.SingleOrDefault(item => item.InstitutionId == requestedInstitutionId.Value);
            if (selected is null) return Forbid();

            // MFA is based on effective permissions in the selected institution, not role names.
            var requiresMfa = await _authRepository.HasSensitiveInstitutionPermissionsAsync(
                user.Id, selected.InstitutionId, cancellationToken);
            if (requiresMfa)
            {
                var mfaResult = await ValidateLoginMfaAsync(user, request);
                if (mfaResult is not null) return mfaResult;
            }

            await _userManager.ResetAccessFailedCountAsync(user);
            return await CreateSession(user, selected.InstitutionId, selected.RoleNames, isSuperAdmin: false, cancellationToken);
        }

        if (memberships.Count > 0)
        {
            return Ok(new
            {
                requiresInstitutionSelection = true,
                user.Id,
                user.Email,
                institutions = memberships.Select(item => new
                {
                    item.InstitutionId,
                    item.Name,
                    item.Code
                })
            });
        }

        return Unauthorized();
    }

    private bool IsAllowedLoginAccount(IdentityUser user)
    {
        var allowedEmails = _configuration.GetSection("Security:AllowedLoginEmails").Get<string[]>() ?? [];
        if (allowedEmails.Length == 0)
            return _environment.IsDevelopment() || _environment.IsEnvironment("Testing");

        return !string.IsNullOrWhiteSpace(user.Email)
            && allowedEmails.Contains(user.Email, StringComparer.OrdinalIgnoreCase);
    }
    private async Task<IActionResult?> ValidateLoginMfaAsync(
        IdentityUser user, LoginRequest request)
    {
        if (!user.TwoFactorEnabled)
            return Ok(new { requiresMfaSetup = true, user.Id, user.Email });

        if (string.IsNullOrWhiteSpace(request.TwoFactorCode)
            && string.IsNullOrWhiteSpace(request.RecoveryCode))
            return Ok(new { requiresMfa = true, user.Id, user.Email });

        var validAuthenticatorCode = !string.IsNullOrWhiteSpace(request.TwoFactorCode)
            && await _userManager.VerifyTwoFactorTokenAsync(
                user, _userManager.Options.Tokens.AuthenticatorTokenProvider, request.TwoFactorCode);
        var validRecoveryCode = !validAuthenticatorCode
            && !string.IsNullOrWhiteSpace(request.RecoveryCode)
            && (await _userManager.RedeemTwoFactorRecoveryCodeAsync(user, request.RecoveryCode)).Succeeded;
        if (!validAuthenticatorCode && !validRecoveryCode)
        {
            await _userManager.AccessFailedAsync(user);
            return Unauthorized();
        }

        await _userManager.ResetAccessFailedCountAsync(user);
        return null;
    }

    [HttpPost("refresh")]
    [EnableRateLimiting("auth-session")]
    [AllowAnonymous]
    public async Task<IActionResult> Refresh([FromBody] RefreshRequest request, CancellationToken cancellationToken)
    {
        if (request is null) return BadRequest();
        if (!string.Equals(Request.Headers["X-EduNation-Client"], "web", StringComparison.Ordinal))
            return StatusCode(StatusCodes.Status403Forbidden);
        var rawRefreshToken = Request.Cookies[GetRefreshCookieName()];
        if (string.IsNullOrWhiteSpace(rawRefreshToken)) return Unauthorized();

        var userId = await _refreshTokens.GetUserIdAsync(rawRefreshToken, cancellationToken);
        if (string.IsNullOrWhiteSpace(userId)) return Unauthorized();

        var user = await _userManager.FindByIdAsync(userId);
        if (user is null || !user.EmailConfirmed || !IsAllowedLoginAccount(user)) return Unauthorized();

        var isSuperAdmin = await _userManager.IsInRoleAsync(user, "SuperAdmin");
        var memberships = await GetActiveMemberships(user.Id, cancellationToken);
        Guid? institutionId = request.InstitutionId;
        IReadOnlyCollection<string> roles;

        if (institutionId.HasValue)
        {
            if (!Guid.TryParse(Request.Headers["X-Institution-Id"], out var refreshScope)
                || refreshScope != institutionId.Value) return BadRequest();

            var selected = memberships.SingleOrDefault(item => item.InstitutionId == institutionId.Value);
            if (selected is null) return Forbid();
            roles = selected.RoleNames;
        }
        else if (isSuperAdmin)
        {
            roles = ["SuperAdmin"];
        }
        else
        {
            return BadRequest(new { error = "InstitutionId is required to refresh an institution-scoped session." });
        }

        var storedInstitutionId = await _refreshTokens.GetInstitutionIdAsync(rawRefreshToken, cancellationToken);
        if (storedInstitutionId.HasValue && storedInstitutionId != institutionId)
            return Unauthorized();

        // Legacy refresh tokens are not institution-bound. They may be upgraded only for
        // non-sensitive memberships; sensitive memberships must re-authenticate with MFA.
        if (!storedInstitutionId.HasValue && institutionId.HasValue
            && await _authRepository.HasSensitiveInstitutionPermissionsAsync(user.Id, institutionId.Value, cancellationToken))
            return Unauthorized(new { error = "Sign in again and complete MFA for this institution." });

        var rotated = await _refreshTokens.RotateAsync(
            rawRefreshToken,
            HttpContext.Connection.RemoteIpAddress?.ToString(),
            cancellationToken,
            institutionId);
        if (rotated is null) return Unauthorized();

        SetRefreshTokenCookie(rotated.Value.RawToken);
        var sessionIsSuperAdmin = !institutionId.HasValue && isSuperAdmin;
        var accessToken = GenerateAccessToken(user, institutionId, roles, sessionIsSuperAdmin);
        return Ok(new
        {
            token = accessToken,
            tokenType = "Bearer",
            expiresIn = 900
        });
    }

    [HttpGet("me")]
    public async Task<IActionResult> Me()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return Unauthorized();
        var user = await _userManager.FindByIdAsync(userId);
        if (user is null) return Unauthorized();

        return Ok(new
        {
            user.Id,
            user.Email,
            roles = User.FindAll(ClaimTypes.Role).Select(claim => claim.Value).Distinct().ToArray(),
            institutionId = User.FindFirstValue("institution_id"),
            institutionRole = User.FindFirstValue("institution_role")
        });
    }

    [HttpGet("institutions")]
    public async Task<IActionResult> GetUserInstitutions(CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return Unauthorized();
        var memberships = await GetActiveMemberships(userId, cancellationToken);
        return Ok(memberships.Select(item => new
        {
            item.InstitutionId,
            item.Name,
            item.Code
        }));
    }

    [HttpPost("switch-institution")]
    public async Task<IActionResult> SwitchInstitution(
        [FromBody] SwitchInstitutionRequest request, CancellationToken cancellationToken)
    {
        if (request is null || request.InstitutionId == Guid.Empty) return BadRequest();
        if (!Guid.TryParse(Request.Headers["X-Institution-Id"], out var requestedScope)
            || requestedScope != request.InstitutionId) return BadRequest();

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return Unauthorized();
        var user = await _userManager.FindByIdAsync(userId);
        if (user is null) return Unauthorized();

        var institutionIsActive = await _authRepository.IsInstitutionActiveAsync(
            request.InstitutionId, cancellationToken);
        if (!institutionIsActive) return NotFound();

        var isSuperAdmin = await _userManager.IsInRoleAsync(user, "SuperAdmin");
        var membership = (await GetActiveMemberships(userId, cancellationToken))
            .SingleOrDefault(item => item.InstitutionId == request.InstitutionId);
        if (membership is null && !isSuperAdmin) return Forbid();

        var currentInstitutionId = Guid.TryParse(User.FindFirstValue("institution_id"), out var currentScope)
            ? currentScope
            : (Guid?)null;
        if (!isSuperAdmin && currentInstitutionId != request.InstitutionId
            && await _authRepository.HasSensitiveInstitutionPermissionsAsync(
                userId, request.InstitutionId, cancellationToken))
            return Unauthorized(new { error = "Sign in again and complete MFA for the selected institution." });

        if (isSuperAdmin)
        {
            if (string.IsNullOrWhiteSpace(request.Reason)
                || request.Reason.Trim().Length < 10
                || request.Reason.Trim().Length > 500)
                return BadRequest(new { error = "SuperAdmin access requires a reason of 10 to 500 characters." });

            await _refreshTokens.RevokeAllAsync(userId, cancellationToken);
            await RevokeSuperAdminGrantsAsync(
                userId, request.Reason, cancellationToken);
            var grant = new SuperAdminAccessGrant(
                userId,
                request.InstitutionId,
                request.Reason,
                DateTimeOffset.UtcNow.AddMinutes(15));

            await _authRepository.AddSuperAdminAccessGrantAsync(
                grant, request.Reason, cancellationToken);
            return await CreateSession(
                user,
                request.InstitutionId,
                membership?.RoleNames ?? ["SuperAdmin"],
                isSuperAdmin: true,
                cancellationToken,
                superAdminGrantId: grant.Id);
        }

        await _refreshTokens.RevokeAllAsync(userId, cancellationToken);
        return await CreateSession(
            user, request.InstitutionId, membership!.RoleNames, isSuperAdmin: false, cancellationToken);
    }

    [HttpPost("logout")]
    [AllowAnonymous]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        if (!string.Equals(Request.Headers["X-EduNation-Client"], "web", StringComparison.Ordinal))
            return StatusCode(StatusCodes.Status403Forbidden);

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var refreshToken = Request.Cookies[GetRefreshCookieName()];
        if (string.IsNullOrWhiteSpace(userId) && !string.IsNullOrWhiteSpace(refreshToken))
            userId = await _refreshTokens.GetUserIdAsync(refreshToken, cancellationToken);

        if (!string.IsNullOrWhiteSpace(userId))
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user is not null) await _userManager.UpdateSecurityStampAsync(user);
            await _refreshTokens.RevokeAllAsync(userId, cancellationToken);
            await RevokeSuperAdminGrantsAsync(
                userId, "User ended the current session.", cancellationToken);
        }
        ClearRefreshTokenCookie();
        return NoContent();
    }

    private async Task<IActionResult> CreateSession(
        IdentityUser user, Guid? institutionId, IReadOnlyCollection<string> roles,
        bool isSuperAdmin, CancellationToken cancellationToken, Guid? superAdminGrantId = null)
    {
        var accessToken = GenerateAccessToken(user, institutionId, roles, isSuperAdmin, superAdminGrantId);
        if (!superAdminGrantId.HasValue)
        {
            var refresh = await _refreshTokens.IssueAsync(
                user.Id, HttpContext.Connection.RemoteIpAddress?.ToString(), cancellationToken, institutionId);
            SetRefreshTokenCookie(refresh.RawToken);
        }
        else
        {
            ClearRefreshTokenCookie();
        }

        return Ok(new
        {
            token = accessToken,
            tokenType = "Bearer",
            expiresIn = 900,
            user.Id,
            user.Email,
            roles,
            activeInstitutionId = institutionId
        });
    }

    private string GetRefreshCookieName()
        => _environment.IsDevelopment()
            ? DevelopmentRefreshCookieName
            : ProductionRefreshCookieName;

    private void SetRefreshTokenCookie(string rawToken)
    {
        Response.Cookies.Append(GetRefreshCookieName(), rawToken, new CookieOptions
        {
            HttpOnly = true,
            Secure = Request.IsHttps || !_environment.IsDevelopment(),
            SameSite = SameSiteMode.Strict,
            Path = "/api/auth",
            Expires = DateTimeOffset.UtcNow.AddDays(7),
            IsEssential = true
        });
    }

    private void ClearRefreshTokenCookie()
    {
        Response.Cookies.Delete(GetRefreshCookieName(), new CookieOptions
        {
            HttpOnly = true,
            Secure = Request.IsHttps || !_environment.IsDevelopment(),
            SameSite = SameSiteMode.Strict,
            Path = "/api/auth",
            IsEssential = true
        });
    }

    private async Task<bool> HasValidPasswordWithLockoutAsync(IdentityUser user, string password)
    {
        if (await _userManager.IsLockedOutAsync(user)) return false;
        if (await _userManager.CheckPasswordAsync(user, password)) return true;

        await _userManager.AccessFailedAsync(user);
        return false;
    }

    private Task RevokeSuperAdminGrantsAsync(
        string userId, string reason, CancellationToken cancellationToken)
        => _authRepository.RevokeSuperAdminGrantsAsync(userId, reason, cancellationToken);

    private async Task<List<ActiveInstitutionMembership>> GetActiveMemberships(
        string userId, CancellationToken cancellationToken)
        => (await _authRepository.GetActiveMembershipsAsync(userId, cancellationToken)).ToList();

    private string GenerateAccessToken(
        IdentityUser user, Guid? institutionId, IEnumerable<string> roles,
        bool isSuperAdmin, Guid? superAdminGrantId = null)
    {
        var validationParameters = _jwtBearerOptions.Get(JwtBearerDefaults.AuthenticationScheme)
            .TokenValidationParameters;
        var signingKey = validationParameters.IssuerSigningKey as SymmetricSecurityKey
            ?? throw new InvalidOperationException("JWT signing key is not configured.");
        var issuer = validationParameters.ValidIssuer ?? "EduNation";
        var audience = validationParameters.ValidAudience ?? "EduNation";

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id),
            new(ClaimTypes.Email, user.Email ?? string.Empty),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
            new("security_stamp", user.SecurityStamp ?? string.Empty)
        };

        var roleList = roles.Distinct(StringComparer.Ordinal).ToList();
        if (isSuperAdmin && (!institutionId.HasValue || superAdminGrantId.HasValue))
            roleList.Add("SuperAdmin");
        if (superAdminGrantId.HasValue)
            claims.Add(new Claim("superadmin_access_id", superAdminGrantId.Value.ToString()));
        foreach (var role in roleList.Distinct(StringComparer.Ordinal))
            claims.Add(new Claim(ClaimTypes.Role, role));

        if (institutionId.HasValue)
        {
            claims.Add(new Claim("institution_id", institutionId.Value.ToString()));
            claims.Add(new Claim("institution_role", roleList.FirstOrDefault(role => role != "SuperAdmin") ?? "SuperAdmin"));
        }

        var credentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer, audience, claims, DateTime.UtcNow, DateTime.UtcNow.AddMinutes(15), credentials);
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private sealed record ActiveMembership(Guid InstitutionId, string Name, string Code, IReadOnlyCollection<string> RoleNames);
    public sealed record MfaSetupRequest(string Email, string Password);
    public sealed record MfaEnableRequest(string Email, string Password, string Code);
    public sealed record MfaRecoveryCodesRequest(string AuthenticatorCode);
    public sealed record EmailRequest(string Email);
    public sealed record ConfirmEmailRequest(string UserId, string Token);
    public sealed record ResetPasswordRequest(string Email, string Token, string NewPassword);
    public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword);
    public sealed record LoginRequest(string Email, string Password, Guid? InstitutionId = null, string? TwoFactorCode = null, string? RecoveryCode = null);
    public sealed record RefreshRequest(Guid? InstitutionId = null);
    public sealed record SwitchInstitutionRequest(Guid InstitutionId, string? Reason = null);
}
