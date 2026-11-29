using System.Net;
using EduNation.Application.Tests.Infrastructure;
using EduNation.Domain.Entities;
using EduNation.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EduNation.Application.Tests.Integration;

public sealed class InstitutionRolePermissionMatrixTests : IClassFixture<CustomWebApplicationFactory>
{
    private static readonly Guid InstitutionId = Guid.Parse("00000000-0000-0000-0000-000000000001");
    private readonly CustomWebApplicationFactory _factory;

    public InstitutionRolePermissionMatrixTests(CustomWebApplicationFactory factory) => _factory = factory;

    [Fact]
    public async Task BuiltInRoles_ShouldOnlyAccessEndpointsGrantedByTheirDefaultPermissionMatrix()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var membership = await db.UserInstitutions.SingleAsync(item =>
            item.UserId == "integration-test-user" && item.InstitutionId == InstitutionId);
        var originalRole = await db.InstitutionRoles.SingleAsync(item =>
            item.InstitutionId == InstitutionId && item.NormalizedName == "TESTOPERATOR");
        var roleNames = new[] { "Owner", "Admin", "Coordinator", "Teacher", "Student", "Guardian" };

        var endpoints = new Dictionary<string, string[]>
        {
            ["students.read"] = ["/api/students"],
            ["teachers.read"] = ["/api/teachers"],
            ["courses.read"] = ["/api/courses"],
            ["academic-periods.read"] = ["/api/academic-periods"],
            ["enrollments.read"] = ["/api/enrollments"],
            ["attendance.read"] = ["/api/attendances/search"],
            ["grades.read"] = ["/api/grades/search"]
        };

        var expectedPermissions = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal)
        {
            ["Owner"] = endpoints.Keys.ToHashSet(StringComparer.Ordinal),
            ["Admin"] = endpoints.Keys.ToHashSet(StringComparer.Ordinal),
            ["Coordinator"] = new HashSet<string>(
                ["students.read", "teachers.read", "courses.read", "enrollments.read",
                 "attendance.read", "grades.read", "academic-periods.read"], StringComparer.Ordinal),
            ["Teacher"] = new HashSet<string>(["courses.read"], StringComparer.Ordinal),
            ["Student"] = new HashSet<string>(StringComparer.Ordinal),
            ["Guardian"] = new HashSet<string>(StringComparer.Ordinal)
        };

        try
        {
            foreach (var roleName in roleNames)
            {
                var role = await db.InstitutionRoles.SingleAsync(item =>
                    item.InstitutionId == InstitutionId
                    && item.NormalizedName == roleName.ToUpperInvariant());
                var previousAssignment = await db.UserInstitutionRoles.SingleAsync(item =>
                    item.UserId == "integration-test-user" && item.InstitutionId == InstitutionId);
                db.UserInstitutionRoles.Remove(previousAssignment);
                db.UserInstitutionRoles.Add(new UserInstitutionRole(
                    "integration-test-user", InstitutionId, role.Id));
                db.Entry(membership).Property(nameof(UserInstitution.Role)).CurrentValue = roleName;
                await db.SaveChangesAsync();

                using var client = _factory.CreateAuthenticatedClient(roleName, InstitutionId);
                foreach (var (permission, paths) in endpoints)
                {
                    foreach (var path in paths)
                    {
                        using var response = await client.GetAsync(path);
                        var shouldBeAllowed = expectedPermissions[roleName].Contains(permission);
                        Assert.True(
                            shouldBeAllowed
                                ? response.StatusCode == HttpStatusCode.OK
                                : response.StatusCode == HttpStatusCode.Forbidden,
                            $"{roleName} access to {path} for {permission} returned {(int)response.StatusCode} ({response.StatusCode}); expected {(shouldBeAllowed ? "200 OK" : "403 Forbidden")}.");
                    }
                }
            }
        }
        finally
        {
            var currentAssignment = await db.UserInstitutionRoles.SingleAsync(item =>
                item.UserId == "integration-test-user" && item.InstitutionId == InstitutionId);
            db.UserInstitutionRoles.Remove(currentAssignment);
            db.UserInstitutionRoles.Add(new UserInstitutionRole(
                "integration-test-user", InstitutionId, originalRole.Id));
            db.Entry(membership).Property(nameof(UserInstitution.Role)).CurrentValue = "TestOperator";
            await db.SaveChangesAsync();
        }
    }
}
