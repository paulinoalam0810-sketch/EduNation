using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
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
            ["grades.read"] = ["/api/grades/search"],
            ["finance.read"] = ["/api/finance/settings", "/api/finance/fee-concepts"]
        };

        var expectedPermissions = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal)
        {
            ["Owner"] = endpoints.Keys.ToHashSet(StringComparer.Ordinal),
            ["Admin"] = endpoints.Keys.ToHashSet(StringComparer.Ordinal),
            ["Coordinator"] = new HashSet<string>(
                ["students.read", "teachers.read", "courses.read", "enrollments.read",
                 "attendance.read", "grades.read", "academic-periods.read", "finance.read"], StringComparer.Ordinal),
            ["Teacher"] = new HashSet<string>(["courses.read"], StringComparer.Ordinal),
            ["Student"] = new HashSet<string>(StringComparer.Ordinal),
            ["Guardian"] = new HashSet<string>(StringComparer.Ordinal)
        };

        try
        {
            foreach (var roleName in roleNames)
            {
                await AssignRoleAsync(db, roleName);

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
            await RestoreOriginalRoleAsync(db, membership, originalRole);
        }
    }

    [Fact]
    public async Task BuiltInRoles_ShouldOnlyPerformWritesGrantedByTheirDefaultPermissionMatrix()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var membership = await db.UserInstitutions.SingleAsync(item =>
            item.UserId == "integration-test-user" && item.InstitutionId == InstitutionId);
        var originalRole = await db.InstitutionRoles.SingleAsync(item =>
            item.InstitutionId == InstitutionId && item.NormalizedName == "TESTOPERATOR");
        var roleNames = new[] { "Owner", "Admin", "Coordinator", "Teacher", "Student", "Guardian" };
        var missingId = Guid.Parse("ffffffff-ffff-4fff-8fff-ffffffffffff");

        var writeActions = new (string Permission, HttpMethod Method, string Path, string? Body)[]
        {
            ("students.manage", HttpMethod.Put, $"/api/students/{missingId}", """{"firstName":"Test","lastName":"Probe","email":"probe@example.test","dateOfBirth":"2000-01-01"}"""),
            ("students.manage", HttpMethod.Delete, $"/api/students/{missingId}", null),
            ("teachers.manage", HttpMethod.Put, $"/api/teachers/{missingId}", """{"firstName":"Test","lastName":"Probe","email":"probe@example.test"}"""),
            ("teachers.manage", HttpMethod.Delete, $"/api/teachers/{missingId}", null),
            ("courses.manage", HttpMethod.Put, $"/api/courses/{missingId}", """{"code":"PROBE","name":"Permission probe","credits":1}"""),
            ("courses.manage", HttpMethod.Delete, $"/api/courses/{missingId}", null),
            ("enrollments.manage", HttpMethod.Delete, $"/api/enrollments/{missingId}", null),
            ("attendance.manage", HttpMethod.Put, $"/api/attendances/{missingId}", "0"),
            ("grades.manage", HttpMethod.Put, $"/api/grades/{missingId}", """{"score":1,"comments":"Permission probe"}"""),
            ("academic-periods.manage", HttpMethod.Put, $"/api/academic-periods/{missingId}", """{"name":"Permission probe"}"""),
            ("academic-periods.manage", HttpMethod.Delete, $"/api/academic-periods/{missingId}", null),
            ("finance.settings.manage", HttpMethod.Put, "/api/finance/settings", """{"currencyCode":"DOP"}"""),
            ("finance.charges.manage", HttpMethod.Post, "/api/finance/fee-concepts", """{"code":"MATRIX_$ROLE$","name":"Permission matrix","category":0,"defaultAmount":100,"description":null}"""),
            ("finance.charges.manage", HttpMethod.Post, "/api/finance/charges", $$"""{"studentId":"{{missingId}}","feeConceptId":"{{missingId}}","academicPeriodId":null,"description":"Probe","amount":100,"dueDate":"2026-11-30"}"""),
            ("finance.payments.record", HttpMethod.Post, "/api/finance/payments", $$"""{"studentId":"{{missingId}}","paymentDate":"2026-11-30","amount":1,"method":0,"allocations":[],"reference":null,"notes":null}"""),
            ("finance.adjustments.approve", HttpMethod.Post, $"/api/finance/charges/{missingId}/adjustments", """{"type":0,"amount":1,"reason":"Permission matrix probe"}""")
        };

        var expectedManagePermissions = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal)
        {
            ["Owner"] = writeActions.Select(action => action.Permission).ToHashSet(StringComparer.Ordinal),
            ["Admin"] = writeActions.Select(action => action.Permission).ToHashSet(StringComparer.Ordinal),
            ["Coordinator"] = new HashSet<string>(["attendance.manage", "finance.charges.manage", "finance.payments.record"], StringComparer.Ordinal),
            ["Teacher"] = new HashSet<string>(StringComparer.Ordinal),
            ["Student"] = new HashSet<string>(StringComparer.Ordinal),
            ["Guardian"] = new HashSet<string>(StringComparer.Ordinal)
        };

        try
        {
            foreach (var roleName in roleNames)
            {
                await AssignRoleAsync(db, roleName);
                using var client = _factory.CreateAuthenticatedClient(roleName, InstitutionId);

                foreach (var action in writeActions)
                {
                    using var request = new HttpRequestMessage(action.Method, action.Path);
                    if (action.Body is not null)
                        request.Content = new StringContent(
                            action.Body.Replace("$ROLE$", roleName.ToUpperInvariant(), StringComparison.Ordinal),
                            Encoding.UTF8, "application/json");

                    using var response = await client.SendAsync(request);
                    var shouldBeAllowed = expectedManagePermissions[roleName].Contains(action.Permission);
                    var expectedStatus = !shouldBeAllowed
                        ? HttpStatusCode.Forbidden
                        : action.Permission switch
                        {
                            "finance.settings.manage" => HttpStatusCode.OK,
                            "finance.charges.manage" when action.Path == "/api/finance/fee-concepts" => HttpStatusCode.Created,
                            _ => HttpStatusCode.NotFound
                        };

                    Assert.True(
                        response.StatusCode == expectedStatus,
                        $"{roleName} {action.Method} {action.Path} for {action.Permission} returned {(int)response.StatusCode} ({response.StatusCode}); expected {(int)expectedStatus} ({expectedStatus}).");
                }

                using var createStudentResponse = await client.PostAsJsonAsync("/api/students", new
                {
                    firstName = "Role",
                    lastName = "Permission Probe",
                    email = $"role-probe-{roleName.ToLowerInvariant()}@example.test",
                    dateOfBirth = "2000-01-01"
                });

                if (roleName is "Owner" or "Admin")
                {
                    Assert.Equal(HttpStatusCode.Created, createStudentResponse.StatusCode);
                    var created = await createStudentResponse.Content.ReadFromJsonAsync<JsonElement>();
                    var studentId = created.GetProperty("id").GetGuid();

                    using var updateResponse = await client.PutAsJsonAsync($"/api/students/{studentId}", new
                    {
                        firstName = "Role",
                        lastName = "Permission Probe Updated",
                        email = $"role-probe-{roleName.ToLowerInvariant()}@example.test",
                        dateOfBirth = "2000-01-01"
                    });
                    Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);

                    using var deactivateResponse = await client.DeleteAsync($"/api/students/{studentId}");
                    Assert.Equal(HttpStatusCode.NoContent, deactivateResponse.StatusCode);
                }
                else
                {
                    Assert.Equal(HttpStatusCode.Forbidden, createStudentResponse.StatusCode);
                }
            }
        }
        finally
        {
            await RestoreOriginalRoleAsync(db, membership, originalRole);
        }
    }

    [Fact]
    public async Task StudentRole_WithExplicitlyGrantedSensitivePermissions_IsStillDenied()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var membership = await db.UserInstitutions.SingleAsync(item =>
            item.UserId == "integration-test-user" && item.InstitutionId == InstitutionId);
        var originalRole = await db.InstitutionRoles.SingleAsync(item =>
            item.InstitutionId == InstitutionId && item.NormalizedName == "TESTOPERATOR");
        var studentRole = await db.InstitutionRoles.SingleAsync(item =>
            item.InstitutionId == InstitutionId && item.NormalizedName == "STUDENT");
        var originalAssignment = await db.UserInstitutionRoles.SingleAsync(item =>
            item.UserId == "integration-test-user" && item.InstitutionId == InstitutionId);
        var dangerousCodes = new[] { "privacy.manage", "finance.read", "finance.payments.record" };
        var injected = dangerousCodes
            .Where(code => !db.InstitutionRolePermissions.Any(item =>
                item.InstitutionId == InstitutionId && item.InstitutionRoleId == studentRole.Id && item.PermissionCode == code))
            .Select(code => new InstitutionRolePermission(InstitutionId, studentRole.Id, code))
            .ToArray();

        try
        {
            db.InstitutionRolePermissions.AddRange(injected);
            db.UserInstitutionRoles.Remove(originalAssignment);
            db.UserInstitutionRoles.Add(new UserInstitutionRole("integration-test-user", InstitutionId, studentRole.Id));
            membership.ChangeLegacyRole(studentRole.Name);
            await db.SaveChangesAsync();

            using var client = _factory.CreateAuthenticatedClient("Student", InstitutionId);
            using var privacy = await client.GetAsync("/api/privacy/retention-policy");
            using var finance = await client.GetAsync("/api/finance/settings");
            using var payments = await client.PostAsJsonAsync("/api/finance/payments", new { amount = 1 });

            Assert.Equal(HttpStatusCode.Forbidden, privacy.StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, finance.StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, payments.StatusCode);
        }
        finally
        {
            var assignment = await db.UserInstitutionRoles.SingleAsync(item =>
                item.UserId == "integration-test-user" && item.InstitutionId == InstitutionId);
            db.UserInstitutionRoles.Remove(assignment);
            db.UserInstitutionRoles.Add(new UserInstitutionRole("integration-test-user", InstitutionId, originalRole.Id));
            membership.ChangeLegacyRole(originalRole.Name);
            db.InstitutionRolePermissions.RemoveRange(injected);
            await db.SaveChangesAsync();
        }
    }
    private static async Task AssignRoleAsync(ApplicationDbContext db, string roleName)
    {
        var role = await db.InstitutionRoles.SingleAsync(item =>
            item.InstitutionId == InstitutionId && item.NormalizedName == roleName.ToUpperInvariant());
        var previousAssignment = await db.UserInstitutionRoles.SingleAsync(item =>
            item.UserId == "integration-test-user" && item.InstitutionId == InstitutionId);
        db.UserInstitutionRoles.Remove(previousAssignment);
        db.UserInstitutionRoles.Add(new UserInstitutionRole(
            "integration-test-user", InstitutionId, role.Id));
        var membership = await db.UserInstitutions.SingleAsync(item =>
            item.UserId == "integration-test-user" && item.InstitutionId == InstitutionId);
        db.Entry(membership).Property(nameof(UserInstitution.Role)).CurrentValue = roleName;
        await db.SaveChangesAsync();
    }

    private static async Task RestoreOriginalRoleAsync(
        ApplicationDbContext db,
        UserInstitution membership,
        InstitutionRole originalRole)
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
