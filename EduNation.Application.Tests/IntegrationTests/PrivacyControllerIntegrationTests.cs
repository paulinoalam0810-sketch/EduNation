using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EduNation.Application.Tests.Infrastructure;
using EduNation.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace EduNation.Application.Tests.Integration;

public sealed class PrivacyControllerIntegrationTests
{
    [Fact]
    public async Task User_CanExportDataAndCreateListAndCancelPrivacyRequest()
    {
        using var factory = new CustomWebApplicationFactory();
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<EduNation.Infrastructure.Persistence.ApplicationDbContext>();
            db.AuditLogs.Add(new AuditLog(
                Guid.Parse("00000000-0000-0000-0000-000000000001"),
                "integration-test-user",
                "Student",
                "privacy-export-redaction-test",
                "Updated",
                """{"changes":{"FirstName":{"before":"PrivateFirstName","after":"NewFirstName"},"LastName":{"before":"PrivateLastName","after":"NewLastName"}},"truncated":false}"""));
            await db.SaveChangesAsync();
        }

        using var client = factory.CreateClient();
        var export = await client.GetAsync("/api/privacy/export");
        var exportFailure = await export.Content.ReadAsStringAsync();
        Assert.True(export.StatusCode == HttpStatusCode.OK, exportFailure);
        Assert.Equal("application/json", export.Content.Headers.ContentType?.MediaType);
        var exportJson = await export.Content.ReadAsStringAsync();
        Assert.Contains("integration-test-user@edunation.test", exportJson);
        Assert.Contains("\"guardianRelationships\"", exportJson);
        Assert.Contains("\"financialRecords\"", exportJson);
        Assert.Contains("\"notifications\"", exportJson);
        Assert.Contains("\"auditActivity\"", exportJson);
        Assert.Contains("[redacted]", exportJson);
        Assert.DoesNotContain("PrivateFirstName", exportJson);
        Assert.DoesNotContain("NewFirstName", exportJson);
        Assert.DoesNotContain("PrivateLastName", exportJson);
        Assert.DoesNotContain("NewLastName", exportJson);

        var created = await client.PostAsJsonAsync("/api/privacy/requests", new
        {
            type = "Erasure",
            description = "Please review my account data."
        });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        using var createdBody = JsonDocument.Parse(await created.Content.ReadAsStringAsync());
        var requestId = createdBody.RootElement.GetProperty("id").GetGuid();

        var duplicate = await client.PostAsJsonAsync("/api/privacy/requests", new { type = "DataAccess" });
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);

        var listResponse = await client.GetAsync("/api/privacy/requests");
        var listContent = await listResponse.Content.ReadAsStringAsync();
        Assert.True(listResponse.IsSuccessStatusCode, listContent);
        var list = JsonSerializer.Deserialize<JsonElement[]>(listContent);
        Assert.NotNull(list);
        Assert.Contains(list, item => item.GetProperty("id").GetGuid() == requestId);

        var cancelled = await client.DeleteAsync($"/api/privacy/requests/{requestId}");
        Assert.Equal(HttpStatusCode.NoContent, cancelled.StatusCode);
    }
    [Fact]
    public async Task CustomRole_WithPrivacyManagePermission_CanReadInstitutionPrivacySettings()
    {
        using var factory = new CustomWebApplicationFactory();
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<EduNation.Infrastructure.Persistence.ApplicationDbContext>();
            var role = await db.InstitutionRoles.SingleAsync(item => item.NormalizedName == "TESTOPERATOR");
            db.InstitutionRolePermissions.Add(new EduNation.Domain.Entities.InstitutionRolePermission(
                Guid.Parse("00000000-0000-0000-0000-000000000001"), role.Id, "privacy.manage"));
            await db.SaveChangesAsync();
        }

        using var client = factory.CreateClient();
        var response = await client.GetAsync("/api/privacy/retention-policy");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }
    [Fact]
    public async Task NonAdministrator_CannotReadInstitutionPrivacySettings()
    {
        using var factory = new CustomWebApplicationFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/privacy/retention-policy");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
