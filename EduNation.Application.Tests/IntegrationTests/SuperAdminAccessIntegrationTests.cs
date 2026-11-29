using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using EduNation.Application.Tests.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace EduNation.Application.Tests.Integration;

public sealed class SuperAdminAccessIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public SuperAdminAccessIntegrationTests(CustomWebApplicationFactory factory) => _factory = factory;

    [Fact]
    public async Task SuperAdmin_ShouldUseGlobalAccessAndAuditedTemporaryInstitutionGrants()
    {
        const string testUserId = "integration-test-user";
        const string reason = "Support investigation approved for integration testing.";

        using var scope = _factory.Services.CreateScope();
        var services = scope.ServiceProvider;
        var userManager = services.GetRequiredService<UserManager<IdentityUser>>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var user = await userManager.FindByIdAsync(testUserId)
            ?? throw new InvalidOperationException("Integration test identity is missing.");

        var superAdminRole = await roleManager.FindByNameAsync("SuperAdmin");
        if (superAdminRole is null)
        {
            var createRole = await roleManager.CreateAsync(new IdentityRole("SuperAdmin"));
            Assert.True(createRole.Succeeded, "Could not create the SuperAdmin identity role.");
        }

        var wasAlreadySuperAdmin = await userManager.IsInRoleAsync(user, "SuperAdmin");
        if (!wasAlreadySuperAdmin)
        {
            var addRole = await userManager.AddToRoleAsync(user, "SuperAdmin");
            Assert.True(addRole.Succeeded, "Could not assign the SuperAdmin identity role.");
        }

        try
        {
            using var globalClient = _factory.CreateAuthenticatedClient("SuperAdmin", null);

            using var institutionsResponse = await globalClient.GetAsync("/api/institutions");
            Assert.Equal(HttpStatusCode.OK, institutionsResponse.StatusCode);

            using var auditResponse = await globalClient.GetAsync("/api/superadmin/audit");
            Assert.Equal(HttpStatusCode.OK, auditResponse.StatusCode);

            var institutionCode = $"SA-{Guid.NewGuid():N}"[..10];
            using var createResponse = await globalClient.PostAsJsonAsync("/api/institutions", new
            {
                name = "SuperAdmin Access Test",
                code = institutionCode,
                reason
            });
            Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

            using var createdInstitution = await JsonDocument.ParseAsync(
                await createResponse.Content.ReadAsStreamAsync());
            var institutionId = createdInstitution.RootElement.GetProperty("id").GetGuid();

            // A global SuperAdmin token cannot be used as an institution-scoped token without a grant.
            using var ungrantedClient = _factory.CreateAuthenticatedClient("SuperAdmin", institutionId);
            using var ungrantedResponse = await ungrantedClient.GetAsync("/api/students");
            Assert.Equal(HttpStatusCode.Forbidden, ungrantedResponse.StatusCode);

            globalClient.DefaultRequestHeaders.Add("X-Institution-Id", institutionId.ToString());
            using var switchResponse = await globalClient.PostAsJsonAsync("/api/auth/switch-institution", new
            {
                institutionId,
                reason
            });
            Assert.Equal(HttpStatusCode.OK, switchResponse.StatusCode);

            using var switchedSession = await JsonDocument.ParseAsync(
                await switchResponse.Content.ReadAsStreamAsync());
            var accessToken = switchedSession.RootElement.GetProperty("token").GetString();
            Assert.False(string.IsNullOrWhiteSpace(accessToken));

            var jwt = new JwtSecurityTokenHandler().ReadJwtToken(accessToken);
            var grantClaim = jwt.Claims.Single(claim => claim.Type == "superadmin_access_id");
            var grantId = Guid.Parse(grantClaim.Value);
            Assert.Contains(jwt.Claims, claim =>
                claim.Type == System.Security.Claims.ClaimTypes.Role && claim.Value == "SuperAdmin");

            using var scopedClient = _factory.CreateAnonymousClient();
            scopedClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", accessToken);

            using var scopedStudentsResponse = await scopedClient.GetAsync("/api/students");
            Assert.Equal(HttpStatusCode.OK, scopedStudentsResponse.StatusCode);

            using var revokeResponse = await globalClient.PostAsJsonAsync(
                $"/api/superadmin/access-grants/{grantId}/revoke",
                new { reason = "The approved support investigation has concluded." });
            Assert.Equal(HttpStatusCode.NoContent, revokeResponse.StatusCode);

            using var revokedAccessResponse = await scopedClient.GetAsync("/api/students");
            Assert.Equal(HttpStatusCode.Forbidden, revokedAccessResponse.StatusCode);

            using var finalAuditResponse = await globalClient.GetAsync("/api/superadmin/audit?page=1&pageSize=100");
            Assert.Equal(HttpStatusCode.OK, finalAuditResponse.StatusCode);
            using var auditDocument = await JsonDocument.ParseAsync(
                await finalAuditResponse.Content.ReadAsStreamAsync());
            var auditItems = auditDocument.RootElement.GetProperty("items").EnumerateArray().ToList();

            Assert.Contains(auditItems, item =>
                item.GetProperty("action").GetString() == "InstitutionCreated"
                && item.GetProperty("institutionId").GetGuid() == institutionId);
            Assert.Contains(auditItems, item =>
                item.GetProperty("action").GetString() == "InstitutionScopeGranted"
                && item.GetProperty("institutionId").GetGuid() == institutionId);
            Assert.Contains(auditItems, item =>
                item.GetProperty("action").GetString() == "SuperAdminAccessGrantRevoked"
                && item.GetProperty("institutionId").GetGuid() == institutionId);
        }
        finally
        {
            if (!wasAlreadySuperAdmin)
            {
                var removeRole = await userManager.RemoveFromRoleAsync(user, "SuperAdmin");
                Assert.True(removeRole.Succeeded, "Could not restore the integration test user's global roles.");
            }
        }
    }

    [Fact]
    public async Task NonSuperAdmin_ShouldNotReadGlobalSuperAdminAudit()
    {
        using var client = _factory.CreateAuthenticatedClient(
            "TestOperator", Guid.Parse("00000000-0000-0000-0000-000000000001"));

        using var response = await client.GetAsync("/api/superadmin/audit");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
