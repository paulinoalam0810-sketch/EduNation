using System.Net;
using System.Buffers.Binary;
using System.Globalization;
using System.Security.Cryptography;
using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using EduNation.Application.Tests.Infrastructure;
using EduNation.API.Security;
using EduNation.Infrastructure.Persistence;

namespace EduNation.Application.Tests.Integration;

public sealed class AuthSecurityIntegrationTests : IDisposable
{
    private static readonly Guid InstitutionId = Guid.Parse("00000000-0000-0000-0000-000000000001");
    private readonly CustomWebApplicationFactory _factory = new();
    private readonly HttpClient _client;

    public AuthSecurityIntegrationTests() => _client = _factory.CreateClient();

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    [Fact]
    public async Task RefreshToken_CannotBeRotatedForAnotherInstitution()
    {
        using var scope = _factory.Services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<RefreshTokenService>();
        var issued = await service.IssueAsync(
            "integration-test-user", null, CancellationToken.None, InstitutionId);

        var crossInstitutionRotation = await service.RotateAsync(
            issued.RawToken, null, CancellationToken.None, Guid.NewGuid());
        Assert.Null(crossInstitutionRotation);

        var sameInstitutionRotation = await service.RotateAsync(
            issued.RawToken, null, CancellationToken.None, InstitutionId);
        Assert.NotNull(sameInstitutionRotation);

        await service.RevokeAllAsync("integration-test-user", CancellationToken.None);
    }

    [Fact]
    public async Task CustomRole_WithSensitivePermission_MustConfigureMfaBeforeLogin()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var role = await db.InstitutionRoles.SingleAsync(item =>
            item.InstitutionId == InstitutionId && item.NormalizedName == "TESTOPERATOR");
        var permission = new EduNation.Domain.Entities.InstitutionRolePermission(
            InstitutionId, role.Id, "privacy.manage");
        db.InstitutionRolePermissions.Add(permission);
        await db.SaveChangesAsync();

        try
        {
            using var scopedClient = _factory.CreateAnonymousClient();
            scopedClient.DefaultRequestHeaders.Add("X-Institution-Id", InstitutionId.ToString());

            using var login = await scopedClient.PostAsJsonAsync("/api/auth/login", new
            {
                Email = "integration-test-user@edunation.test",
                Password = "TestPassword123!",
                InstitutionId
            });
            Assert.Equal(HttpStatusCode.OK, login.StatusCode);
            using var loginDocument = JsonDocument.Parse(await login.Content.ReadAsStringAsync());
            Assert.True(loginDocument.RootElement.GetProperty("requiresMfaSetup").GetBoolean());

            using var setup = await scopedClient.PostAsJsonAsync("/api/auth/mfa/setup", new
            {
                Email = "integration-test-user@edunation.test",
                Password = "TestPassword123!"
            });
            Assert.Equal(HttpStatusCode.OK, setup.StatusCode);
            using var setupDocument = JsonDocument.Parse(await setup.Content.ReadAsStringAsync());
            Assert.False(string.IsNullOrWhiteSpace(setupDocument.RootElement.GetProperty("sharedKey").GetString()));
        }
        finally
        {
            db.InstitutionRolePermissions.Remove(permission);
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    public async Task Register_ShouldBeDisabled_AndRequireInvitation()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/register", new
        {
            Email = $"new-{Guid.NewGuid():N}@example.com",
            Password = "Password123!",
            Role = "SuperAdmin"
        });

        Assert.Equal(HttpStatusCode.Gone, response.StatusCode);
    }

    [Fact]
    public async Task MfaSetup_ShouldApplyIdentityLockoutAfterRepeatedInvalidPasswords()
    {
        using var anonymousClient = _factory.CreateAnonymousClient();
        var email = $"mfa-lockout-{Guid.NewGuid():N}@edunation.test";
        using var bootstrapResponse = await anonymousClient.PostAsJsonAsync("/api/bootstrap/superadmin", new
        {
            BootstrapKey = "TestOnlySuperAdminBootstrapKey_1234567890",
            Email = email,
            Password = "StrongPassword123!"
        });
        Assert.Equal(HttpStatusCode.Created, bootstrapResponse.StatusCode);

        for (var attempt = 0; attempt < 5; attempt++)
        {
            using var failedSetup = await anonymousClient.PostAsJsonAsync("/api/auth/mfa/setup", new
            {
                Email = email,
                Password = "WrongPassword123!"
            });
            Assert.Equal(HttpStatusCode.Unauthorized, failedSetup.StatusCode);
        }

        using var lockedSetup = await anonymousClient.PostAsJsonAsync("/api/auth/mfa/setup", new
        {
            Email = email,
            Password = "StrongPassword123!"
        });
        Assert.Equal(HttpStatusCode.Unauthorized, lockedSetup.StatusCode);

        using var scope = _factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        var user = await userManager.FindByEmailAsync(email);
        Assert.NotNull(user);
        Assert.True(await userManager.IsLockedOutAsync(user));
    }

    [Fact]
    public async Task SuperAdminBootstrap_ShouldCreateOnlyTheFirstGlobalAdministrator()
    {
        using var anonymousClient = _factory.CreateAnonymousClient();
        var email = $"root-{Guid.NewGuid():N}@edunation.test";
        var bootstrapPayload = new
        {
            BootstrapKey = "TestOnlySuperAdminBootstrapKey_1234567890",
            Email = email,
            Password = "StrongPassword123!"
        };

        using var response = await anonymousClient.PostAsJsonAsync("/api/bootstrap/superadmin", bootstrapPayload);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        using var secondResponse = await anonymousClient.PostAsJsonAsync(
            "/api/bootstrap/superadmin",
            new
            {
                BootstrapKey = "TestOnlySuperAdminBootstrapKey_1234567890",
                Email = $"second-{Guid.NewGuid():N}@edunation.test",
                Password = "StrongPassword123!"
            });
        Assert.Equal(HttpStatusCode.Conflict, secondResponse.StatusCode);

        using var loginResponse = await anonymousClient.PostAsJsonAsync("/api/auth/login", new
        {
            Email = email,
            Password = "StrongPassword123!"
        });
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
        using var loginDocument = JsonDocument.Parse(await loginResponse.Content.ReadAsStringAsync());
        Assert.True(loginDocument.RootElement.GetProperty("requiresMfaSetup").GetBoolean());
    }

    [Fact]
    public async Task SuperAdmin_ShouldRequireMfaAndAcceptAuthenticatorRecoveryCodes()
    {
        using var anonymousClient = _factory.CreateAnonymousClient();
        var email = $"mfa-root-{Guid.NewGuid():N}@edunation.test";
        using var bootstrapResponse = await anonymousClient.PostAsJsonAsync("/api/bootstrap/superadmin", new
        {
            BootstrapKey = "TestOnlySuperAdminBootstrapKey_1234567890",
            Email = email,
            Password = "StrongPassword123!"
        });
        Assert.Equal(HttpStatusCode.Created, bootstrapResponse.StatusCode);

        using var setupResponse = await anonymousClient.PostAsJsonAsync("/api/auth/mfa/setup", new
        {
            Email = email,
            Password = "StrongPassword123!"
        });
        Assert.Equal(HttpStatusCode.OK, setupResponse.StatusCode);

        using var setupDocument = JsonDocument.Parse(await setupResponse.Content.ReadAsStringAsync());
        var sharedKey = setupDocument.RootElement.GetProperty("sharedKey").GetString()!;
        var setupCode = GenerateTotpCode(sharedKey);

        using var scope = _factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        var user = await userManager.FindByEmailAsync(email);
        Assert.NotNull(user);
        using var enableResponse = await anonymousClient.PostAsJsonAsync("/api/auth/mfa/enable", new
        {
            Email = email,
            Password = "StrongPassword123!",
            Code = setupCode
        });
        var enableBody = await enableResponse.Content.ReadAsStringAsync();
        Assert.True(enableResponse.StatusCode == HttpStatusCode.OK, enableBody);
        using var enableDocument = JsonDocument.Parse(await enableResponse.Content.ReadAsStringAsync());
        Assert.Equal(10, enableDocument.RootElement.GetProperty("recoveryCodes").GetArrayLength());
        var recoveryCode = enableDocument.RootElement.GetProperty("recoveryCodes")[0].GetString();

        using var loginWithoutMfa = await anonymousClient.PostAsJsonAsync("/api/auth/login", new
        {
            Email = email,
            Password = "StrongPassword123!"
        });
        Assert.Equal(HttpStatusCode.OK, loginWithoutMfa.StatusCode);
        using var mfaRequiredDocument = JsonDocument.Parse(await loginWithoutMfa.Content.ReadAsStringAsync());
        Assert.True(mfaRequiredDocument.RootElement.GetProperty("requiresMfa").GetBoolean());

        using var loginWithRecoveryCode = await anonymousClient.PostAsJsonAsync("/api/auth/login", new
        {
            Email = email,
            Password = "StrongPassword123!",
            RecoveryCode = recoveryCode
        });
        Assert.Equal(HttpStatusCode.OK, loginWithRecoveryCode.StatusCode);

        using var reusedRecoveryCode = await anonymousClient.PostAsJsonAsync("/api/auth/login", new
        {
            Email = email,
            Password = "StrongPassword123!",
            RecoveryCode = recoveryCode
        });
        Assert.Equal(HttpStatusCode.Unauthorized, reusedRecoveryCode.StatusCode);

        var loginCode = GenerateTotpCode(sharedKey);
        using var loginWithMfa = await anonymousClient.PostAsJsonAsync("/api/auth/login", new
        {
            Email = email,
            Password = "StrongPassword123!",
            TwoFactorCode = loginCode
        });
        Assert.Equal(HttpStatusCode.OK, loginWithMfa.StatusCode);
    }

    [Fact]
    public async Task MfaLogin_ShouldLockOutAccountAfterRepeatedInvalidAuthenticatorCodes()
    {
        using var anonymousClient = _factory.CreateAnonymousClient();
        var email = $"mfa-lockout-{Guid.NewGuid():N}@edunation.test";
        using var bootstrapResponse = await anonymousClient.PostAsJsonAsync("/api/bootstrap/superadmin", new
        {
            BootstrapKey = "TestOnlySuperAdminBootstrapKey_1234567890",
            Email = email,
            Password = "StrongPassword123!"
        });
        Assert.Equal(HttpStatusCode.Created, bootstrapResponse.StatusCode);

        using var setupResponse = await anonymousClient.PostAsJsonAsync("/api/auth/mfa/setup", new
        {
            Email = email,
            Password = "StrongPassword123!"
        });
        Assert.Equal(HttpStatusCode.OK, setupResponse.StatusCode);
        using var setupDocument = JsonDocument.Parse(await setupResponse.Content.ReadAsStringAsync());
        var sharedKey = setupDocument.RootElement.GetProperty("sharedKey").GetString()!;
        var validCode = GenerateTotpCode(sharedKey);

        using var enableResponse = await anonymousClient.PostAsJsonAsync("/api/auth/mfa/enable", new
        {
            Email = email,
            Password = "StrongPassword123!",
            Code = validCode
        });
        Assert.Equal(HttpStatusCode.OK, enableResponse.StatusCode);

        for (var attempt = 0; attempt < 5; attempt++)
        {
            using var invalidLogin = await anonymousClient.PostAsJsonAsync("/api/auth/login", new
            {
                Email = email,
                Password = "StrongPassword123!",
                TwoFactorCode = "000000"
            });
            Assert.Equal(HttpStatusCode.Unauthorized, invalidLogin.StatusCode);
        }

        using var scope = _factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        var user = await userManager.FindByEmailAsync(email);
        Assert.NotNull(user);
        Assert.True(await userManager.IsLockedOutAsync(user!));

        using var loginWhileLocked = await anonymousClient.PostAsJsonAsync("/api/auth/login", new
        {
            Email = email,
            Password = "StrongPassword123!",
            TwoFactorCode = validCode
        });
        Assert.Equal(HttpStatusCode.Unauthorized, loginWhileLocked.StatusCode);
    }

    [Fact]
    public async Task SuperAdmin_ShouldNeedAuditedScopeBeforeAccessingInstitutionData()
    {
        using var anonymousClient = _factory.CreateAnonymousClient();
        var email = $"scoped-root-{Guid.NewGuid():N}@edunation.test";
        using var bootstrapResponse = await anonymousClient.PostAsJsonAsync("/api/bootstrap/superadmin", new
        {
            BootstrapKey = "TestOnlySuperAdminBootstrapKey_1234567890",
            Email = email,
            Password = "StrongPassword123!"
        });
        Assert.Equal(HttpStatusCode.Created, bootstrapResponse.StatusCode);

        using var setupResponse = await anonymousClient.PostAsJsonAsync("/api/auth/mfa/setup", new
        {
            Email = email,
            Password = "StrongPassword123!"
        });
        Assert.Equal(HttpStatusCode.OK, setupResponse.StatusCode);

        using var setupDocument = JsonDocument.Parse(await setupResponse.Content.ReadAsStringAsync());
        var sharedKey = setupDocument.RootElement.GetProperty("sharedKey").GetString()!;
        var setupCode = GenerateTotpCode(sharedKey);

        using var scope = _factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        var user = await userManager.FindByEmailAsync(email);
        Assert.NotNull(user);
        using var enableResponse = await anonymousClient.PostAsJsonAsync("/api/auth/mfa/enable", new
        {
            Email = email,
            Password = "StrongPassword123!",
            Code = setupCode
        });
        var enableBody = await enableResponse.Content.ReadAsStringAsync();
        Assert.True(enableResponse.StatusCode == HttpStatusCode.OK, enableBody);

        var loginCode = GenerateTotpCode(sharedKey);
        using var loginResponse = await anonymousClient.PostAsJsonAsync("/api/auth/login", new
        {
            Email = email,
            Password = "StrongPassword123!",
            TwoFactorCode = loginCode
        });
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
        using var loginDocument = JsonDocument.Parse(await loginResponse.Content.ReadAsStringAsync());
        var globalToken = loginDocument.RootElement.GetProperty("token").GetString();
        Assert.False(string.IsNullOrWhiteSpace(globalToken));
        var decodedToken = new JwtSecurityTokenHandler().ReadJwtToken(globalToken!);
        Assert.Equal("EduNation", decodedToken.Issuer);
        var tokenUserId = decodedToken.Claims.FirstOrDefault(claim => claim.Type == "sub")?.Value
            ?? decodedToken.Claims.FirstOrDefault(claim => claim.Type == System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        Assert.Equal(user!.Id, tokenUserId);
        var tokenStamp = decodedToken.Claims.Single(claim => claim.Type == "security_stamp").Value;
        var jwtOptions = _factory.Services.GetRequiredService<IOptionsMonitor<JwtBearerOptions>>()
            .Get(JwtBearerDefaults.AuthenticationScheme);
        new JwtSecurityTokenHandler().ValidateToken(globalToken!, jwtOptions.TokenValidationParameters, out _);
        using (var verificationScope = _factory.Services.CreateScope())
        {
            var verificationUserManager = verificationScope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
            var currentUser = await verificationUserManager.FindByEmailAsync(email);
            Assert.NotNull(currentUser);
            Assert.Equal(currentUser!.SecurityStamp, tokenStamp);
        }

        using var globalClient = _factory.CreateAnonymousClient();
        globalClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", globalToken);

        using var globalMeResponse = await globalClient.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.OK, globalMeResponse.StatusCode);

        using var unscopedResponse = await globalClient.GetAsync($"/api/institutions/{InstitutionId}/users");
        Assert.Equal(HttpStatusCode.Forbidden, unscopedResponse.StatusCode);

        using var createInstitutionResponse = await globalClient.PostAsJsonAsync("/api/institutions", new
        {
            Name = $"Provisioned Academy {Guid.NewGuid():N}",
            Code = $"ROOT{Guid.NewGuid():N}"[..12],
            Reason = "Creating a new customer institution."
        });
        var createInstitutionBody = await createInstitutionResponse.Content.ReadAsStringAsync();
        Assert.True(createInstitutionResponse.StatusCode == HttpStatusCode.Created, createInstitutionBody);
        using var createdInstitutionDocument = JsonDocument.Parse(createInstitutionBody);
        var scopedInstitutionId = createdInstitutionDocument.RootElement.GetProperty("id").GetGuid();

        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var provisionedRoles = await dbContext.InstitutionRoles.IgnoreQueryFilters()
            .Where(item => item.InstitutionId == scopedInstitutionId)
            .ToListAsync();
        Assert.Equal(6, provisionedRoles.Count);
        var ownerRole = provisionedRoles.Single(item => item.NormalizedName == "OWNER");
        var provisionedCoordinator = provisionedRoles.Single(item => item.NormalizedName == "COORDINATOR");
        var provisionedTeacher = provisionedRoles.Single(item => item.NormalizedName == "TEACHER");
        var provisionedMessagingPermissions = await dbContext.InstitutionRolePermissions.IgnoreQueryFilters()
            .Where(item => item.InstitutionId == scopedInstitutionId
                && (item.InstitutionRoleId == provisionedCoordinator.Id || item.InstitutionRoleId == provisionedTeacher.Id)
                && (item.PermissionCode == "messages.read" || item.PermissionCode == "messages.send"))
            .ToListAsync();
        Assert.Equal(4, provisionedMessagingPermissions.Count);
        Assert.Contains(provisionedMessagingPermissions, item => item.InstitutionRoleId == provisionedCoordinator.Id && item.PermissionCode == "messages.read");
        Assert.Contains(provisionedMessagingPermissions, item => item.InstitutionRoleId == provisionedCoordinator.Id && item.PermissionCode == "messages.send");
        Assert.Contains(provisionedMessagingPermissions, item => item.InstitutionRoleId == provisionedTeacher.Id && item.PermissionCode == "messages.read");
        Assert.Contains(provisionedMessagingPermissions, item => item.InstitutionRoleId == provisionedTeacher.Id && item.PermissionCode == "messages.send");

        using var missingReasonRequest = new HttpRequestMessage(HttpMethod.Post, "/api/auth/switch-institution")
        {
            Content = JsonContent.Create(new { InstitutionId = scopedInstitutionId })
        };
        missingReasonRequest.Headers.Add("X-Institution-Id", scopedInstitutionId.ToString());
        using var missingReasonResponse = await globalClient.SendAsync(missingReasonRequest);
        Assert.Equal(HttpStatusCode.BadRequest, missingReasonResponse.StatusCode);

        using var switchRequest = new HttpRequestMessage(HttpMethod.Post, "/api/auth/switch-institution")
        {
            Content = JsonContent.Create(new
            {
                InstitutionId = scopedInstitutionId,
                Reason = "Investigating a reported institution security incident."
            })
        };
        switchRequest.Headers.Add("X-Institution-Id", scopedInstitutionId.ToString());
        using var switchResponse = await globalClient.SendAsync(switchRequest);
        Assert.Equal(HttpStatusCode.OK, switchResponse.StatusCode);
        using var switchDocument = JsonDocument.Parse(await switchResponse.Content.ReadAsStringAsync());
        var scopedToken = switchDocument.RootElement.GetProperty("token").GetString();

        using var scopedClient = _factory.CreateAnonymousClient();
        scopedClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", scopedToken);
        scopedClient.DefaultRequestHeaders.Add("X-Institution-Id", scopedInstitutionId.ToString());

        using var scopedResponse = await scopedClient.GetAsync($"/api/institutions/{scopedInstitutionId}/users");
        Assert.Equal(HttpStatusCode.OK, scopedResponse.StatusCode);

        var invitedEmail = $"first-owner-{Guid.NewGuid():N}@edunation.test";
        using var ownerInvitationResponse = await scopedClient.PostAsJsonAsync(
            $"/api/institutions/{scopedInstitutionId}/invitations/owner",
            new
            {
                Email = invitedEmail,
                RoleId = ownerRole.Id,
                Reason = "Assigning the first institutional Owner."
            });
        var ownerInvitationBody = await ownerInvitationResponse.Content.ReadAsStringAsync();
        Assert.True(ownerInvitationResponse.StatusCode == HttpStatusCode.Created, ownerInvitationBody);
        using var ownerInvitationDocument = JsonDocument.Parse(ownerInvitationBody);
        Assert.True(ownerInvitationDocument.RootElement.GetProperty("emailQueued").GetBoolean());
        Assert.False(ownerInvitationDocument.RootElement.TryGetProperty("token", out _));
        var invitationToken = await EmailOutboxTestHelper.GetInvitationTokenAsync(
            _factory.Services, dbContext, invitedEmail);

        using var invitationClient = _factory.CreateAnonymousClient();
        using var acceptOwnerResponse = await invitationClient.PostAsJsonAsync(
            $"/api/invitations/accept?institutionId={scopedInstitutionId}",
            new { Token = invitationToken, Password = "StrongPassword123!" });
        var acceptOwnerBody = await acceptOwnerResponse.Content.ReadAsStringAsync();
        Assert.True(acceptOwnerResponse.StatusCode == HttpStatusCode.OK, acceptOwnerBody);

        var firstOwner = await userManager.FindByEmailAsync(invitedEmail);
        Assert.NotNull(firstOwner);
        var firstOwnerMembership = await dbContext.UserInstitutions.SingleAsync(item =>
            item.UserId == firstOwner!.Id && item.InstitutionId == scopedInstitutionId);
        Assert.Equal("Owner", firstOwnerMembership.Role);

        var grant = await dbContext.SuperAdminAccessGrants.SingleAsync(item =>
            item.UserId == user!.Id && item.InstitutionId == scopedInstitutionId && item.RevokedAt == null);

        using (var auditPageResponse = await globalClient.GetAsync("/api/superadmin/audit?page=1&pageSize=5"))
        {
            Assert.Equal(HttpStatusCode.OK, auditPageResponse.StatusCode);
            using var auditPage = JsonDocument.Parse(await auditPageResponse.Content.ReadAsStringAsync());
            Assert.Equal(1, auditPage.RootElement.GetProperty("page").GetInt32());
            Assert.Equal(5, auditPage.RootElement.GetProperty("pageSize").GetInt32());
            Assert.True(auditPage.RootElement.GetProperty("total").GetInt32() > 0);
            Assert.True(auditPage.RootElement.GetProperty("items").GetArrayLength() > 0);
        }

        using (var invalidRevokeResponse = await globalClient.PostAsJsonAsync(
            $"/api/superadmin/access-grants/{grant.Id}/revoke",
            new { Reason = "Too short" }))
        {
            Assert.Equal(HttpStatusCode.BadRequest, invalidRevokeResponse.StatusCode);
            using var invalidBody = JsonDocument.Parse(await invalidRevokeResponse.Content.ReadAsStringAsync());
            Assert.Equal(
                "A reason of 10 to 500 characters is required.",
                invalidBody.RootElement.GetProperty("error").GetString());
        }

        using var revokeRequest = new HttpRequestMessage(
            HttpMethod.Post, $"/api/superadmin/access-grants/{grant.Id}/revoke")
        {
            Content = JsonContent.Create(new { Reason = "The investigation access window has ended." })
        };
        using var revokeResponse = await globalClient.SendAsync(revokeRequest);
        Assert.Equal(HttpStatusCode.NoContent, revokeResponse.StatusCode);

        using var afterRevokeResponse = await scopedClient.GetAsync($"/api/institutions/{scopedInstitutionId}/users");
        Assert.Equal(HttpStatusCode.Forbidden, afterRevokeResponse.StatusCode);
    }

    [Fact]
    public async Task Login_ShouldReturnUnauthorized_WhenCredentialsAreInvalid()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/login", new
        {
            Email = "integration-test-user@edunation.test",
            Password = "WrongPassword123!"
        });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_ShouldIssueShortLivedAccessAndRefreshTokens()
    {
        var twoFactorCode = await EnableTestUserMfaAsync();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
        {
            Content = JsonContent.Create(new
            {
                Email = "integration-test-user@edunation.test",
                Password = "TestPassword123!",
                TwoFactorCode = twoFactorCode
            })
        };
        request.Headers.Add("X-Institution-Id", InstitutionId.ToString());

        using var response = await _client.SendAsync(request);
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.OK, body);

        using var document = JsonDocument.Parse(body);
        Assert.False(string.IsNullOrWhiteSpace(document.RootElement.GetProperty("token").GetString()));
        Assert.False(document.RootElement.TryGetProperty("refreshToken", out _));
        var setCookie = Assert.Single(response.Headers.GetValues("Set-Cookie"));
        Assert.Contains("EduNation.RefreshToken=", setCookie, StringComparison.Ordinal);
        Assert.Contains("httponly", setCookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", setCookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("path=/api/auth", setCookie, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(900, document.RootElement.GetProperty("expiresIn").GetInt32());
    }

    [Fact]
    public async Task Refresh_ShouldRotateHttpOnlyCookie_AndRejectReuse()
    {
        var twoFactorCode = await EnableTestUserMfaAsync();
        using var loginRequest = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
        {
            Content = JsonContent.Create(new
            {
                Email = "integration-test-user@edunation.test",
                Password = "TestPassword123!",
                TwoFactorCode = twoFactorCode
            })
        };
        loginRequest.Headers.Add("X-Institution-Id", InstitutionId.ToString());

        using var loginResponse = await _client.SendAsync(loginRequest);
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
        var originalCookie = Assert.Single(loginResponse.Headers.GetValues("Set-Cookie")).Split(';')[0];

        using var refreshRequest = new HttpRequestMessage(HttpMethod.Post, "/api/auth/refresh")
        {
            Content = JsonContent.Create(new { InstitutionId })
        };
        refreshRequest.Headers.Add("X-Institution-Id", InstitutionId.ToString());
        refreshRequest.Headers.Add("Cookie", originalCookie);
        refreshRequest.Headers.Add("X-EduNation-Client", "web");

        using var refreshClient = _factory.CreateAnonymousClient();
        using var refreshResponse = await refreshClient.SendAsync(refreshRequest);
        Assert.Equal(HttpStatusCode.OK, refreshResponse.StatusCode);
        using var refreshDocument = JsonDocument.Parse(await refreshResponse.Content.ReadAsStringAsync());
        Assert.False(refreshDocument.RootElement.TryGetProperty("refreshToken", out _));
        var replacementCookie = Assert.Single(refreshResponse.Headers.GetValues("Set-Cookie")).Split(';')[0];
        Assert.NotEqual(originalCookie, replacementCookie);

        using var reuseRequest = new HttpRequestMessage(HttpMethod.Post, "/api/auth/refresh")
        {
            Content = JsonContent.Create(new { InstitutionId })
        };
        reuseRequest.Headers.Add("X-Institution-Id", InstitutionId.ToString());
        reuseRequest.Headers.Add("Cookie", originalCookie);
        reuseRequest.Headers.Add("X-EduNation-Client", "web");
        using var reuseClient = _factory.CreateAnonymousClient();
        using var reuseResponse = await reuseClient.SendAsync(reuseRequest);
        Assert.Equal(HttpStatusCode.Unauthorized, reuseResponse.StatusCode);
    }

    [Fact]
    public async Task Refresh_ShouldRejectCookieRequestsWithoutWebClientHeader()
    {
        var twoFactorCode = await EnableTestUserMfaAsync();
        using var loginRequest = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
        {
            Content = JsonContent.Create(new
            {
                Email = "integration-test-user@edunation.test",
                Password = "TestPassword123!",
                TwoFactorCode = twoFactorCode
            })
        };
        loginRequest.Headers.Add("X-Institution-Id", InstitutionId.ToString());

        using var loginResponse = await _client.SendAsync(loginRequest);
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
        var refreshCookie = Assert.Single(loginResponse.Headers.GetValues("Set-Cookie")).Split(';')[0];

        using var refreshRequest = new HttpRequestMessage(HttpMethod.Post, "/api/auth/refresh")
        {
            Content = JsonContent.Create(new { InstitutionId })
        };
        refreshRequest.Headers.Add("X-Institution-Id", InstitutionId.ToString());
        refreshRequest.Headers.Add("Cookie", refreshCookie);

        using var refreshClient = _factory.CreateAnonymousClient();
        using var refreshResponse = await refreshClient.SendAsync(refreshRequest);
        Assert.Equal(HttpStatusCode.Forbidden, refreshResponse.StatusCode);
    }

    [Fact]
    public async Task Logout_ShouldRevokeRefreshSessionsAndClearCookie()
    {
        var twoFactorCode = await EnableTestUserMfaAsync();
        using var loginRequest = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
        {
            Content = JsonContent.Create(new
            {
                Email = "integration-test-user@edunation.test",
                Password = "TestPassword123!",
                TwoFactorCode = twoFactorCode
            })
        };
        loginRequest.Headers.Add("X-Institution-Id", InstitutionId.ToString());

        using var loginResponse = await _client.SendAsync(loginRequest);
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
        var refreshCookie = Assert.Single(loginResponse.Headers.GetValues("Set-Cookie")).Split(';')[0];

        using var logoutRequest = new HttpRequestMessage(HttpMethod.Post, "/api/auth/logout");
        logoutRequest.Headers.Add("Cookie", refreshCookie);
        logoutRequest.Headers.Add("X-EduNation-Client", "web");
        using var logoutClient = _factory.CreateAnonymousClient();
        using var logoutResponse = await logoutClient.SendAsync(logoutRequest);
        Assert.Equal(HttpStatusCode.NoContent, logoutResponse.StatusCode);
        Assert.Contains("expires=", Assert.Single(logoutResponse.Headers.GetValues("Set-Cookie")), StringComparison.OrdinalIgnoreCase);

        using var staleAccessResponse = await _client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, staleAccessResponse.StatusCode);

        using var refreshRequest = new HttpRequestMessage(HttpMethod.Post, "/api/auth/refresh")
        {
            Content = JsonContent.Create(new { InstitutionId })
        };
        refreshRequest.Headers.Add("X-Institution-Id", InstitutionId.ToString());
        refreshRequest.Headers.Add("Cookie", refreshCookie);
        refreshRequest.Headers.Add("X-EduNation-Client", "web");
        using var refreshClient = _factory.CreateAnonymousClient();
        using var refreshResponse = await refreshClient.SendAsync(refreshRequest);
        Assert.Equal(HttpStatusCode.Unauthorized, refreshResponse.StatusCode);
    }

    [Fact]
    public async Task ProtectedEndpoint_ShouldReturnUnauthorized_WhenNoToken()
    {
        _client.DefaultRequestHeaders.Authorization = null;
        var response = await _client.GetAsync("/api/institutions");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task CreateInstitution_ShouldReturnForbidden_WhenUserIsNotSuperAdmin()
    {
        var response = await _client.PostAsJsonAsync("/api/institutions", new { Name = "Test", Code = "TEST" });
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task ProtectedEndpoint_ShouldReturnUnauthorized_WhenTokenIsInvalid()
    {
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "invalid.token.value");
        var response = await _client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private async Task<string> EnableTestUserMfaAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        var user = await userManager.FindByEmailAsync("integration-test-user@edunation.test");
        Assert.NotNull(user);

        await userManager.ResetAuthenticatorKeyAsync(user);
        var sharedKey = await userManager.GetAuthenticatorKeyAsync(user);
        Assert.False(string.IsNullOrWhiteSpace(sharedKey));
        var result = await userManager.SetTwoFactorEnabledAsync(user, true);
        Assert.True(result.Succeeded, string.Join("; ", result.Errors.Select(error => error.Description)));
        return GenerateTotpCode(sharedKey!);
    }

    private static string GenerateTotpCode(string base32Secret)
    {
        const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
        var normalized = base32Secret.TrimEnd('=').ToUpperInvariant();
        var secret = new List<byte>();
        var buffer = 0;
        var bitsLeft = 0;

        foreach (var character in normalized)
        {
            var value = alphabet.IndexOf(character);
            if (value < 0) throw new ArgumentException("Invalid Base32 secret.", nameof(base32Secret));
            buffer = (buffer << 5) | value;
            bitsLeft += 5;
            if (bitsLeft >= 8)
            {
                bitsLeft -= 8;
                secret.Add((byte)((buffer >> bitsLeft) & 0xff));
            }
        }

        var counter = DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 30;
        Span<byte> counterBytes = stackalloc byte[8];
        BinaryPrimitives.WriteInt64BigEndian(counterBytes, counter);
        var hash = HMACSHA1.HashData(secret.ToArray(), counterBytes);
        var offset = hash[^1] & 0x0f;
        var binaryCode = ((hash[offset] & 0x7f) << 24)
            | ((hash[offset + 1] & 0xff) << 16)
            | ((hash[offset + 2] & 0xff) << 8)
            | (hash[offset + 3] & 0xff);

        return (binaryCode % 1_000_000).ToString("D6", CultureInfo.InvariantCulture);
    }
}
