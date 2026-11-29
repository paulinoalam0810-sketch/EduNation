using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using EduNation.Application.Tests.Infrastructure;
using EduNation.Domain.Entities;
using EduNation.Infrastructure.Persistence;

namespace EduNation.Application.Tests.Integration;

public sealed class IdentityIntegrityTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public IdentityIntegrityTests(CustomWebApplicationFactory factory) => _factory = factory;

    [Fact]
    public async Task UserInstitutionRole_ShouldRequireMatchingInstitutionMembership()
    {
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var role = await dbContext.InstitutionRoles.SingleAsync(item =>
            item.InstitutionId == Guid.Parse("00000000-0000-0000-0000-000000000001")
            && item.NormalizedName == "STUDENT");

        dbContext.UserInstitutionRoles.Add(new UserInstitutionRole(
            "orphan-membership-user", role.InstitutionId, role.Id));

        await Assert.ThrowsAsync<DbUpdateException>(() => dbContext.SaveChangesAsync());
        dbContext.ChangeTracker.Clear();
    }

    [Fact]
    public async Task SuperAdminAuditLog_ShouldRejectUpdatesAndDeletes()
    {
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var log = new SuperAdminAuditLog(
            "integration-test-user",
            null,
            "AuditImmutabilityTest",
            "Verifying audit records cannot be altered.");

        dbContext.SuperAdminAuditLogs.Add(log);
        await dbContext.SaveChangesAsync();

        dbContext.Entry(log).Property(item => item.Reason).CurrentValue =
            "Attempted alteration of audit record.";
        await Assert.ThrowsAsync<InvalidOperationException>(() => dbContext.SaveChangesAsync());

        dbContext.Entry(log).State = EntityState.Unchanged;
        dbContext.SuperAdminAuditLogs.Remove(log);
        await Assert.ThrowsAsync<InvalidOperationException>(() => dbContext.SaveChangesAsync());
        dbContext.ChangeTracker.Clear();
    }
}
