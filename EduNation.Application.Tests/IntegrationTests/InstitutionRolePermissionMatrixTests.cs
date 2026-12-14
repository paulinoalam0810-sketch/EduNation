using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using EduNation.Application.Tests.Infrastructure;
using EduNation.Domain.Entities;
using EduNation.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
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
            db.Entry(membership).Property(nameof(UserInstitution.AccountType)).CurrentValue = "Student";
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
            db.Entry(membership).Property(nameof(UserInstitution.AccountType)).CurrentValue = "Staff";
            db.InstitutionRolePermissions.RemoveRange(injected);
            await db.SaveChangesAsync();
        }
    }
    [Fact]
    public async Task MemberManager_CannotPromoteAnotherMemberToAdmin()
    {
        const string targetUserId = "admin-promotion-target";
        using var scope = _factory.Services.CreateScope();
        var services = scope.ServiceProvider;
        var db = services.GetRequiredService<ApplicationDbContext>();
        var userManager = services.GetRequiredService<UserManager<IdentityUser>>();

        var actorRole = await db.InstitutionRoles.SingleAsync(item =>
            item.InstitutionId == InstitutionId && item.NormalizedName == "TESTOPERATOR");
        var adminRole = await db.InstitutionRoles.SingleAsync(item =>
            item.InstitutionId == InstitutionId && item.NormalizedName == "ADMIN");
        if (!await db.InstitutionRolePermissions.AnyAsync(item =>
                item.InstitutionId == InstitutionId
                && item.InstitutionRoleId == actorRole.Id
                && item.PermissionCode == "institution.members.manage"))
        {
            db.InstitutionRolePermissions.Add(new InstitutionRolePermission(
                InstitutionId, actorRole.Id, "institution.members.manage"));
        }

        var targetUser = await userManager.FindByIdAsync(targetUserId);
        if (targetUser is null)
        {
            targetUser = new IdentityUser
            {
                Id = targetUserId,
                UserName = targetUserId,
                Email = "admin-promotion-target@edunation.test",
                EmailConfirmed = true
            };
            var createResult = await userManager.CreateAsync(targetUser, "TestPassword123!");
            Assert.True(createResult.Succeeded, string.Join("; ", createResult.Errors.Select(error => error.Description)));
        }

        if (!await db.UserInstitutions.AnyAsync(item =>
                item.UserId == targetUserId && item.InstitutionId == InstitutionId))
        {
            db.UserInstitutions.Add(new UserInstitution(targetUserId, InstitutionId, actorRole.Name));
            db.UserInstitutionRoles.Add(new UserInstitutionRole(targetUserId, InstitutionId, actorRole.Id));
        }

        await db.SaveChangesAsync();

        using var client = _factory.CreateAuthenticatedClient("TestOperator", InstitutionId);
        using var response = await client.PutAsJsonAsync(
            $"/api/institutions/{InstitutionId}/members/{targetUserId}/roles",
            new { roleIds = new[] { adminRole.Id } });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

        var persistedRoleIds = await db.UserInstitutionRoles.AsNoTracking()
            .Where(item => item.UserId == targetUserId && item.InstitutionId == InstitutionId)
            .Select(item => item.InstitutionRoleId)
            .ToListAsync();
        Assert.Equal(new[] { actorRole.Id }, persistedRoleIds);
    }

    [Fact]
    public async Task Owner_CannotPromoteStudentAccountToAdmin()
    {
        const string targetUserId = "student-admin-promotion-target";
        using var scope = _factory.Services.CreateScope();
        var services = scope.ServiceProvider;
        var db = services.GetRequiredService<ApplicationDbContext>();
        var userManager = services.GetRequiredService<UserManager<IdentityUser>>();
        var actorMembership = await db.UserInstitutions.SingleAsync(item =>
            item.UserId == "integration-test-user" && item.InstitutionId == InstitutionId);
        var actorRole = await db.InstitutionRoles.SingleAsync(item =>
            item.InstitutionId == InstitutionId && item.NormalizedName == "TESTOPERATOR");
        var ownerRole = await db.InstitutionRoles.SingleAsync(item =>
            item.InstitutionId == InstitutionId && item.NormalizedName == "OWNER");
        var studentRole = await db.InstitutionRoles.SingleAsync(item =>
            item.InstitutionId == InstitutionId && item.NormalizedName == "STUDENT");
        var adminRole = await db.InstitutionRoles.SingleAsync(item =>
            item.InstitutionId == InstitutionId && item.NormalizedName == "ADMIN");

        var targetUser = await userManager.FindByIdAsync(targetUserId);
        if (targetUser is null)
        {
            targetUser = new IdentityUser
            {
                Id = targetUserId,
                UserName = targetUserId,
                Email = "student-admin-promotion-target@edunation.test",
                EmailConfirmed = true
            };
            var createResult = await userManager.CreateAsync(targetUser, "TestPassword123!");
            Assert.True(createResult.Succeeded, string.Join("; ", createResult.Errors.Select(error => error.Description)));
        }

        if (!await db.UserInstitutions.AnyAsync(item =>
                item.UserId == targetUserId && item.InstitutionId == InstitutionId))
        {
            db.UserInstitutions.Add(new UserInstitution(targetUserId, InstitutionId, studentRole.Name));
            db.UserInstitutionRoles.Add(new UserInstitutionRole(targetUserId, InstitutionId, studentRole.Id));
        }

        var actorAssignment = await db.UserInstitutionRoles.SingleAsync(item =>
            item.UserId == "integration-test-user" && item.InstitutionId == InstitutionId);
        db.UserInstitutionRoles.Remove(actorAssignment);
        db.UserInstitutionRoles.Add(new UserInstitutionRole("integration-test-user", InstitutionId, ownerRole.Id));
        actorMembership.ChangeLegacyRole(ownerRole.Name);
        await db.SaveChangesAsync();

        try
        {
            using var client = _factory.CreateAuthenticatedClient("Owner", InstitutionId);
            using var response = await client.PutAsJsonAsync(
                $"/api/institutions/{InstitutionId}/members/{targetUserId}/roles",
                new { roleIds = new[] { adminRole.Id } });

            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
            var targetMembership = await db.UserInstitutions.SingleAsync(item =>
                item.UserId == targetUserId && item.InstitutionId == InstitutionId);
            Assert.Equal("Student", targetMembership.AccountType);
        }
        finally
        {
            var targetAssignments = await db.UserInstitutionRoles
                .Where(item => item.UserId == targetUserId && item.InstitutionId == InstitutionId)
                .ToListAsync();
            db.UserInstitutionRoles.RemoveRange(targetAssignments);
            var targetMembership = await db.UserInstitutions.SingleOrDefaultAsync(item =>
                item.UserId == targetUserId && item.InstitutionId == InstitutionId);
            if (targetMembership is not null) db.UserInstitutions.Remove(targetMembership);
            var currentActorAssignment = await db.UserInstitutionRoles.SingleAsync(item =>
                item.UserId == "integration-test-user" && item.InstitutionId == InstitutionId);
            db.UserInstitutionRoles.Remove(currentActorAssignment);
            db.UserInstitutionRoles.Add(new UserInstitutionRole("integration-test-user", InstitutionId, actorRole.Id));
            actorMembership.ChangeLegacyRole(actorRole.Name);
            await db.SaveChangesAsync();
            var persistedTarget = await userManager.FindByIdAsync(targetUserId);
            if (persistedTarget is not null) await userManager.DeleteAsync(persistedTarget);
        }
    }

    [Fact]
    public async Task StudentAccount_WithCustomRoleAndSensitivePermission_IsStillDenied()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var membership = await db.UserInstitutions.SingleAsync(item =>
            item.UserId == "integration-test-user" && item.InstitutionId == InstitutionId);
        var originalRole = await db.InstitutionRoles.SingleAsync(item =>
            item.InstitutionId == InstitutionId && item.NormalizedName == "TESTOPERATOR");
        var originalAssignment = await db.UserInstitutionRoles.SingleAsync(item =>
            item.UserId == "integration-test-user" && item.InstitutionId == InstitutionId);

        var customRole = await db.InstitutionRoles.SingleOrDefaultAsync(item =>
            item.InstitutionId == InstitutionId && item.NormalizedName == "STUDENTCUSTOMADMINPROBE");
        if (customRole is null)
        {
            customRole = new InstitutionRole(InstitutionId, "StudentCustomAdminProbe", isSystem: false);
            db.InstitutionRoles.Add(customRole);
            await db.SaveChangesAsync();
        }

        var permission = new InstitutionRolePermission(InstitutionId, customRole.Id, "privacy.manage");
        var permissionAlreadyExists = await db.InstitutionRolePermissions.AnyAsync(item =>
            item.InstitutionId == InstitutionId
            && item.InstitutionRoleId == customRole.Id
            && item.PermissionCode == "privacy.manage");
        if (!permissionAlreadyExists) db.InstitutionRolePermissions.Add(permission);

        try
        {
            db.UserInstitutionRoles.Remove(originalAssignment);
            db.UserInstitutionRoles.Add(new UserInstitutionRole(
                "integration-test-user", InstitutionId, customRole.Id));
            membership.ChangeLegacyRole(customRole.Name);
            db.Entry(membership).Property(nameof(UserInstitution.AccountType)).CurrentValue = "Student";
            await db.SaveChangesAsync();

            using var client = _factory.CreateAuthenticatedClient("StudentCustomAdminProbe", InstitutionId);
            using var response = await client.GetAsync("/api/privacy/retention-policy");

            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
            Assert.Equal(customRole.Name, membership.Role);
            Assert.Equal("Student", membership.AccountType);
        }
        finally
        {
            var currentAssignment = await db.UserInstitutionRoles.SingleAsync(item =>
                item.UserId == "integration-test-user" && item.InstitutionId == InstitutionId);
            db.UserInstitutionRoles.Remove(currentAssignment);
            db.UserInstitutionRoles.Add(new UserInstitutionRole(
                "integration-test-user", InstitutionId, originalRole.Id));
            membership.ChangeLegacyRole(originalRole.Name);
            db.Entry(membership).Property(nameof(UserInstitution.AccountType)).CurrentValue = "Staff";
            if (!permissionAlreadyExists) db.InstitutionRolePermissions.Remove(permission);
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    public async Task MessagingEndpoints_ShouldBeAvailableOnlyToStaffRoles()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var membership = await db.UserInstitutions.SingleAsync(item =>
            item.UserId == "integration-test-user" && item.InstitutionId == InstitutionId);
        var originalRole = await db.InstitutionRoles.SingleAsync(item =>
            item.InstitutionId == InstitutionId && item.NormalizedName == "TESTOPERATOR");
        var roleNames = new[] { "Owner", "Admin", "Coordinator", "Teacher", "Student", "Guardian" };
        var protectedPaths = new[] { "/api/messages", "/api/messages/recipients" };

        try
        {
            foreach (var roleName in roleNames)
            {
                await AssignRoleAsync(db, roleName);
                using var client = _factory.CreateAuthenticatedClient(roleName, InstitutionId);
                foreach (var path in protectedPaths)
                {
                    using var response = await client.GetAsync(path);
                    var shouldBeAllowed = roleName is "Owner" or "Admin" or "Coordinator" or "Teacher";
                    Assert.True(
                        shouldBeAllowed ? response.StatusCode == HttpStatusCode.OK : response.StatusCode == HttpStatusCode.Forbidden,
                        $"{roleName} access to {path} returned {(int)response.StatusCode} ({response.StatusCode}).");
                }
            }
        }
        finally
        {
            await RestoreOriginalRoleAsync(db, membership, originalRole);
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
        db.Entry(membership).Property(nameof(UserInstitution.AccountType)).CurrentValue = roleName switch
        {
            "Student" => "Student",
            "Teacher" => "Teacher",
            "Guardian" or "Parent" => "Guardian",
            _ => "Staff"
        };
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
        db.Entry(membership).Property(nameof(UserInstitution.AccountType)).CurrentValue = "Staff";
        await db.SaveChangesAsync();
    }
}
