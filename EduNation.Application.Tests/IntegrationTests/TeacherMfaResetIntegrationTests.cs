using System.Buffers.Binary;
using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using EduNation.Application.Tests.Infrastructure;
using EduNation.API.Security;
using EduNation.Domain.Entities;
using EduNation.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EduNation.Application.Tests.Integration;

public sealed class TeacherMfaResetIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private static readonly Guid InstitutionId = Guid.Parse("00000000-0000-0000-0000-000000000001");
    private readonly CustomWebApplicationFactory _factory;

    public TeacherMfaResetIntegrationTests(CustomWebApplicationFactory factory) => _factory = factory;

    [Fact]
    public async Task SuperAdmin_CanResetOnlyTeacherMfa_AndTeacherCanSelfEnrollAgain()
    {
        const string password = "TeacherStrongPassword123!";
        const string reason = "Teacher lost access to the registered authenticator.";
        var email = $"teacher-mfa-{Guid.NewGuid():N}@edunation.test";
        string teacherId;

        using (var scope = _factory.Services.CreateScope())
        {
            var services = scope.ServiceProvider;
            var userManager = services.GetRequiredService<UserManager<IdentityUser>>();
            var db = services.GetRequiredService<ApplicationDbContext>();
            var actor = await userManager.FindByIdAsync("integration-test-user")
                ?? throw new InvalidOperationException("Integration test actor is missing.");
            var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
            var superAdminRole = await roleManager.FindByNameAsync("SuperAdmin");
            if (superAdminRole is null)
            {
                var roleCreated = await roleManager.CreateAsync(new IdentityRole("SuperAdmin"));
                Assert.True(roleCreated.Succeeded);
            }
            if (!await userManager.IsInRoleAsync(actor, "SuperAdmin"))
            {
                var roleAssigned = await userManager.AddToRoleAsync(actor, "SuperAdmin");
                Assert.True(roleAssigned.Succeeded);
            }

            var teacher = new IdentityUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true
            };
            var created = await userManager.CreateAsync(teacher, password);
            Assert.True(created.Succeeded, string.Join("; ", created.Errors.Select(error => error.Description)));
            teacherId = teacher.Id;

            var teacherRole = await db.InstitutionRoles.SingleAsync(role =>
                role.InstitutionId == InstitutionId && role.NormalizedName == "TEACHER");
            db.UserInstitutions.Add(new UserInstitution(teacher.Id, InstitutionId, "Teacher"));
            db.UserInstitutionRoles.Add(new UserInstitutionRole(teacher.Id, InstitutionId, teacherRole.Id));
            await db.SaveChangesAsync();

            await userManager.ResetAuthenticatorKeyAsync(teacher);
            var enabled = await userManager.SetTwoFactorEnabledAsync(teacher, true);
            Assert.True(enabled.Succeeded);
        }

        using var refreshScope = _factory.Services.CreateScope();
        var refreshTokens = refreshScope.ServiceProvider.GetRequiredService<RefreshTokenService>();
        await refreshTokens.IssueAsync(teacherId, null, CancellationToken.None, InstitutionId);

        using var superAdmin = _factory.CreateAuthenticatedClient("SuperAdmin", null);
        using var resetResponse = await superAdmin.PostAsJsonAsync("/api/superadmin/mfa/teacher-reset", new
        {
            institutionId = InstitutionId,
            email,
            reason
        });
        var resetBody = await resetResponse.Content.ReadAsStringAsync();
        Assert.True(resetResponse.StatusCode == HttpStatusCode.OK, $"Reset endpoint returned {(int)resetResponse.StatusCode}: {resetBody}");

        using (var verifyScope = _factory.Services.CreateScope())
        {
            var services = verifyScope.ServiceProvider;
            var userManager = services.GetRequiredService<UserManager<IdentityUser>>();
            var db = services.GetRequiredService<ApplicationDbContext>();
            var teacher = await userManager.FindByIdAsync(teacherId);
            Assert.NotNull(teacher);
            Assert.False(teacher!.TwoFactorEnabled);
            Assert.Empty(await db.RefreshTokens.Where(token => token.UserId == teacherId && token.RevokedAt == null).ToListAsync());
            Assert.Contains(await db.SuperAdminAuditLogs.Where(item =>
                item.TargetUserId == teacherId && item.Action == "TeacherMfaReset").ToListAsync(),
                item => item.Reason == reason);
            Assert.True(await db.UserInstitutions.AnyAsync(item =>
                item.UserId == teacherId && item.InstitutionId == InstitutionId
                && item.Status == MembershipStatus.Active && item.AccountType == "Teacher"));
            Assert.True(await db.UserInstitutionRoles.AnyAsync(item =>
                item.UserId == teacherId && item.InstitutionId == InstitutionId));
        }

        using var teacherClient = _factory.CreateAnonymousClient();
        teacherClient.DefaultRequestHeaders.Add("X-Institution-Id", InstitutionId.ToString());
        using var loginResponse = await teacherClient.PostAsJsonAsync("/api/auth/login", new
        {
            email,
            password,
            institutionId = InstitutionId
        });
        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);
        using var loginDocument = JsonDocument.Parse(await loginResponse.Content.ReadAsStringAsync());
        Assert.True(loginDocument.RootElement.GetProperty("requiresMfaSetup").GetBoolean());

        using var setupResponse = await teacherClient.PostAsJsonAsync("/api/auth/mfa/setup", new { email, password });
        var setupBody = await setupResponse.Content.ReadAsStringAsync();
        Assert.True(setupResponse.StatusCode == HttpStatusCode.OK, setupBody);
        using var setupDocument = JsonDocument.Parse(setupBody);
        var sharedKey = setupDocument.RootElement.GetProperty("sharedKey").GetString();
        Assert.False(string.IsNullOrWhiteSpace(sharedKey));

        using var enableResponse = await teacherClient.PostAsJsonAsync("/api/auth/mfa/enable", new
        {
            email,
            password,
            code = GenerateTotpCode(sharedKey!)
        });
        var enableBody = await enableResponse.Content.ReadAsStringAsync();
        Assert.True(enableResponse.StatusCode == HttpStatusCode.OK, enableBody);
        using var enableDocument = JsonDocument.Parse(enableBody);
        Assert.Equal(10, enableDocument.RootElement.GetProperty("recoveryCodes").GetArrayLength());

        using var finalScope = _factory.Services.CreateScope();
        var finalUserManager = finalScope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        var finalTeacher = await finalUserManager.FindByIdAsync(teacherId);
        Assert.NotNull(finalTeacher);
        Assert.True(finalTeacher!.TwoFactorEnabled);
    }

    [Fact]
    public async Task NonSuperAdmin_CannotResetTeacherMfa()
    {
        using var client = _factory.CreateAuthenticatedClient(
            "TestOperator", InstitutionId);
        using var response = await client.PostAsJsonAsync("/api/superadmin/mfa/teacher-reset", new
        {
            institutionId = InstitutionId,
            email = "teacher@edunation.test",
            reason = "Approved teacher authenticator recovery."
        });
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    private static string GenerateTotpCode(string base32Secret)
    {
        const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
        var secret = new List<byte>();
        var buffer = 0;
        var bitsLeft = 0;
        foreach (var character in base32Secret.TrimEnd('=').ToUpperInvariant())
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

        Span<byte> counter = stackalloc byte[8];
        BinaryPrimitives.WriteInt64BigEndian(counter, DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 30);
        var hash = HMACSHA1.HashData(secret.ToArray(), counter);
        var offset = hash[^1] & 0x0f;
        var binary = ((hash[offset] & 0x7f) << 24)
            | ((hash[offset + 1] & 0xff) << 16)
            | ((hash[offset + 2] & 0xff) << 8)
            | (hash[offset + 3] & 0xff);
        return (binary % 1_000_000).ToString("D6", CultureInfo.InvariantCulture);
    }
}
