using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using EduNation.Application.Tests.Infrastructure;
using EduNation.Domain.Entities;
using EduNation.Infrastructure.Persistence;

namespace EduNation.Application.Tests.Integration;

public sealed class InstitutionRolesRepositoryIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private static readonly Guid InstitutionId =
        Guid.Parse("00000000-0000-0000-0000-000000000001");

    private readonly CustomWebApplicationFactory _factory;

    public InstitutionRolesRepositoryIntegrationTests(CustomWebApplicationFactory factory)
        => _factory = factory;

    [Fact]
    public async Task InstitutionRoles_ShouldSupportCatalogCreateRenamePermissionReplacementAndDeactivation()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var membership = await db.UserInstitutions.SingleAsync(item =>
            item.UserId == "integration-test-user" && item.InstitutionId == InstitutionId);
        var currentAssignment = await db.UserInstitutionRoles.SingleAsync(item =>
            item.UserId == "integration-test-user" && item.InstitutionId == InstitutionId);
        var ownerRole = await db.InstitutionRoles.SingleAsync(item =>
            item.InstitutionId == InstitutionId && item.NormalizedName == "OWNER");
        var testOperatorRole = await db.InstitutionRoles.SingleAsync(item =>
            item.InstitutionId == InstitutionId && item.NormalizedName == "TESTOPERATOR");

        db.UserInstitutionRoles.Remove(currentAssignment);
        db.UserInstitutionRoles.Add(new UserInstitutionRole("integration-test-user", InstitutionId, ownerRole.Id));
        membership.ChangeLegacyRole("Owner");
        await db.SaveChangesAsync();

        try
        {
        using var client = _factory.CreateAuthenticatedClient("Owner", InstitutionId);

        using (var catalogResponse = await client.GetAsync(
            $"/api/institutions/{InstitutionId}/permissions"))
        {
            Assert.Equal(HttpStatusCode.OK, catalogResponse.StatusCode);
            var catalog = await catalogResponse.Content.ReadFromJsonAsync<JsonElement[]>();
            Assert.NotNull(catalog);
            Assert.Contains(catalog, item => item.GetProperty("code").GetString() == "students.read");
        }

        var originalName = $"TestRole-{Guid.NewGuid():N}"[..20];
        using var createResponse = await client.PostAsJsonAsync(
            $"/api/institutions/{InstitutionId}/roles",
            new { Name = originalName, Description = "Integration test role" });

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var created = await createResponse.Content.ReadFromJsonAsync<RoleCreatedResponse>();
        Assert.NotNull(created);

        var renamed = originalName + "-Renamed";
        using (var renameResponse = await client.PutAsJsonAsync(
            $"/api/institutions/{InstitutionId}/roles/{created.Id}",
            new { Name = renamed, Description = "Renamed integration test role" }))
        {
            Assert.Equal(HttpStatusCode.NoContent, renameResponse.StatusCode);
        }

        using (var replacePermissionsResponse = await client.PutAsJsonAsync(
            $"/api/institutions/{InstitutionId}/roles/{created.Id}/permissions",
            new { PermissionCodes = new[] { "students.read", "students.manage" } }))
        {
            Assert.Equal(HttpStatusCode.NoContent, replacePermissionsResponse.StatusCode);
        }

        using (var permissionsResponse = await client.GetAsync(
            $"/api/institutions/{InstitutionId}/roles/{created.Id}/permissions"))
        {
            Assert.Equal(HttpStatusCode.OK, permissionsResponse.StatusCode);
            var permissions = await permissionsResponse.Content.ReadFromJsonAsync<string[]>();
            Assert.NotNull(permissions);
            Assert.Equal(new[] { "students.manage", "students.read" }, permissions);
        }

        using (var rolesResponse = await client.GetAsync($"/api/institutions/{InstitutionId}/roles"))
        {
            Assert.Equal(HttpStatusCode.OK, rolesResponse.StatusCode);
            var roles = await rolesResponse.Content.ReadFromJsonAsync<JsonElement[]>();
            Assert.NotNull(roles);
            Assert.Contains(roles, item =>
                item.GetProperty("id").GetGuid() == created.Id
                && item.GetProperty("name").GetString() == renamed);
        }

        using (var deactivateResponse = await client.DeleteAsync(
            $"/api/institutions/{InstitutionId}/roles/{created.Id}"))
        {
            Assert.Equal(HttpStatusCode.NoContent, deactivateResponse.StatusCode);
        }

        using (var rolesAfterDeactivation = await client.GetAsync(
            $"/api/institutions/{InstitutionId}/roles"))
        {
            var roles = await rolesAfterDeactivation.Content.ReadFromJsonAsync<JsonElement[]>();
            Assert.NotNull(roles);
            Assert.DoesNotContain(roles, item => item.GetProperty("id").GetGuid() == created.Id);
        }

        }
        finally
        {
            var assignments = await db.UserInstitutionRoles
                .Where(item => item.UserId == "integration-test-user" && item.InstitutionId == InstitutionId)
                .ToListAsync();
            db.UserInstitutionRoles.RemoveRange(assignments);
            db.UserInstitutionRoles.Add(new UserInstitutionRole(
                "integration-test-user", InstitutionId, testOperatorRole.Id));
            membership.ChangeLegacyRole("TestOperator");
            await db.SaveChangesAsync();
        }
    }

    private sealed record RoleCreatedResponse(Guid Id, string Name);
}