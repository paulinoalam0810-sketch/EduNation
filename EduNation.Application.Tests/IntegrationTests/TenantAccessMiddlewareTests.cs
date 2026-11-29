using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using EduNation.Application.Tests.Infrastructure;
using EduNation.Domain.Entities;
using EduNation.Infrastructure.Persistence;

namespace EduNation.Application.Tests.Integration;

public sealed class TenantAccessMiddlewareTests : IClassFixture<CustomWebApplicationFactory>
{
    private const string TestUserId = "integration-test-user";
    private static readonly Guid InstitutionId = Guid.Parse("00000000-0000-0000-0000-000000000001");

    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public TenantAccessMiddlewareTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task TenantEndpoints_ShouldRejectRevokedMembershipInactiveInstitutionAndStaleRole()
    {
        using (var scope = _factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var membership = await dbContext.UserInstitutions.SingleAsync(item =>
                item.UserId == TestUserId && item.InstitutionId == InstitutionId);
            var institution = await dbContext.Institutions.SingleAsync(item => item.Id == InstitutionId);

            using (var baselineResponse = await _client.GetAsync("/api/students"))
            {
                Assert.Equal(HttpStatusCode.OK, baselineResponse.StatusCode);
            }

            dbContext.Entry(membership).Property(nameof(UserInstitution.Role)).CurrentValue = "Teacher";
            await dbContext.SaveChangesAsync();

            using (var staleRoleResponse = await _client.GetAsync("/api/students"))
            {
                Assert.Equal(HttpStatusCode.Forbidden, staleRoleResponse.StatusCode);
            }

            dbContext.Entry(membership).Property(nameof(UserInstitution.Role)).CurrentValue = "Student";
            dbContext.Entry(institution).Property(nameof(Institution.IsActive)).CurrentValue = false;
            await dbContext.SaveChangesAsync();

            using (var inactiveInstitutionResponse = await _client.GetAsync("/api/students"))
            {
                Assert.Equal(HttpStatusCode.Forbidden, inactiveInstitutionResponse.StatusCode);
            }

            dbContext.Entry(institution).Property(nameof(Institution.IsActive)).CurrentValue = true;
            dbContext.UserInstitutions.Remove(membership);
            await dbContext.SaveChangesAsync();

            using (var revokedMembershipResponse = await _client.GetAsync("/api/students"))
            {
                Assert.Equal(HttpStatusCode.Forbidden, revokedMembershipResponse.StatusCode);
            }

            dbContext.UserInstitutions.Add(new UserInstitution(TestUserId, InstitutionId, "Student"));
            await dbContext.SaveChangesAsync();
        }
    }
}
