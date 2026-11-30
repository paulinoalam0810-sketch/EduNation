using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EduNation.Application.Tests.Infrastructure;
using Xunit;

namespace EduNation.Application.Tests.Integration;

public sealed class PrivacyControllerIntegrationTests
{
    [Fact]
    public async Task User_CanExportDataAndCreateListAndCancelPrivacyRequest()
    {
        using var factory = new CustomWebApplicationFactory();
        using var client = factory.CreateClient();

        var export = await client.GetAsync("/api/privacy/export");
        Assert.Equal(HttpStatusCode.OK, export.StatusCode);
        Assert.Equal("application/json", export.Content.Headers.ContentType?.MediaType);
        var exportJson = await export.Content.ReadAsStringAsync();
        Assert.Contains("integration-test-user@edunation.test", exportJson);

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
    public async Task NonAdministrator_CannotReadInstitutionPrivacySettings()
    {
        using var factory = new CustomWebApplicationFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/privacy/retention-policy");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
