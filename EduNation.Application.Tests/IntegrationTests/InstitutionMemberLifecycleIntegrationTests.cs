using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EduNation.Application.Tests.Infrastructure;
using EduNation.Domain.Entities;
using EduNation.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EduNation.Application.Tests.Integration;

public sealed class InstitutionMemberLifecycleIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private static readonly Guid InstitutionId =
        Guid.Parse("00000000-0000-0000-0000-000000000001");

    private readonly CustomWebApplicationFactory _factory;

    public InstitutionMemberLifecycleIntegrationTests(CustomWebApplicationFactory factory)
        => _factory = factory;

    [Fact]
    public async Task Owner_ShouldManageMemberRolesAndLifecycle_WhileProtectingTheLastOwner()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();

        var actingUserId = "integration-test-user";
        var actingMembership = await db.UserInstitutions.SingleAsync(item =>
            item.UserId == actingUserId && item.InstitutionId == InstitutionId);
        var ownerRole = await db.InstitutionRoles.SingleAsync(item =>
            item.InstitutionId == InstitutionId && item.NormalizedName == "OWNER");
        var testOperatorRole = await db.InstitutionRoles.SingleAsync(item =>
            item.InstitutionId == InstitutionId && item.NormalizedName == "TESTOPERATOR");
        var teacherRole = await db.InstitutionRoles.SingleAsync(item =>
            item.InstitutionId == InstitutionId && item.NormalizedName == "TEACHER");
        var studentRole = await db.InstitutionRoles.SingleAsync(item =>
            item.InstitutionId == InstitutionId && item.NormalizedName == "STUDENT");

        var actingAssignments = await db.UserInstitutionRoles
            .Where(item => item.UserId == actingUserId && item.InstitutionId == InstitutionId)
            .ToListAsync();
        db.UserInstitutionRoles.RemoveRange(actingAssignments);
        db.UserInstitutionRoles.Add(new UserInstitutionRole(actingUserId, InstitutionId, ownerRole.Id));
        actingMembership.ChangeLegacyRole(ownerRole.Name);

        var targetEmail = $"member-{Guid.NewGuid():N}@edunation.test";
        var targetUser = new IdentityUser
        {
            UserName = targetEmail,
            Email = targetEmail,
            EmailConfirmed = true
        };
        var createUser = await users.CreateAsync(targetUser, "TestPassword123!");
        Assert.True(createUser.Succeeded, string.Join("; ", createUser.Errors.Select(error => error.Description)));

        db.UserInstitutions.Add(new UserInstitution(targetUser.Id, InstitutionId, studentRole.Name));
        db.UserInstitutionRoles.Add(new UserInstitutionRole(targetUser.Id, InstitutionId, studentRole.Id));
        await db.SaveChangesAsync();

        try
        {
            using var ownerClient = _factory.CreateAuthenticatedClient("Owner", InstitutionId);
            var memberRoute = $"/api/institutions/{InstitutionId}/members/{targetUser.Id}";

            using (var rolesResponse = await ownerClient.GetAsync($"{memberRoute}/roles"))
            {
                Assert.Equal(HttpStatusCode.OK, rolesResponse.StatusCode);
                using var rolesJson = JsonDocument.Parse(await rolesResponse.Content.ReadAsStringAsync());
                Assert.Equal((int)MembershipStatus.Active, rolesJson.RootElement.GetProperty("status").GetInt32());
                Assert.Contains(rolesJson.RootElement.GetProperty("roles").EnumerateArray(),
                    item => item.GetProperty("name").GetString() == "Student");
            }

            var previousSecurityStamp = targetUser.SecurityStamp;
            using (var replaceResponse = await ownerClient.PutAsJsonAsync(
                $"{memberRoute}/roles", new { RoleIds = new[] { teacherRole.Id } }))
            {
                Assert.Equal(HttpStatusCode.NoContent, replaceResponse.StatusCode);
            }

            await db.Entry(targetUser).ReloadAsync();
            Assert.NotEqual(previousSecurityStamp, targetUser.SecurityStamp);
            var targetMembership = await db.UserInstitutions.SingleAsync(item =>
                item.UserId == targetUser.Id && item.InstitutionId == InstitutionId);
            await db.Entry(targetMembership).ReloadAsync();
            Assert.Equal("Teacher", targetMembership.Role);
            Assert.True(await db.UserInstitutionRoles.AnyAsync(item =>
                item.UserId == targetUser.Id
                && item.InstitutionId == InstitutionId
                && item.InstitutionRoleId == teacherRole.Id));

            using (var ownerAssignmentResponse = await ownerClient.PutAsJsonAsync(
                $"{memberRoute}/roles", new { RoleIds = new[] { ownerRole.Id } }))
            {
                Assert.Equal(HttpStatusCode.Forbidden, ownerAssignmentResponse.StatusCode);
            }

            using (var invalidRoleResponse = await ownerClient.PutAsJsonAsync(
                $"{memberRoute}/roles", new { RoleIds = new[] { Guid.NewGuid() } }))
            {
                Assert.Equal(HttpStatusCode.BadRequest, invalidRoleResponse.StatusCode);
            }

            using (var suspendResponse = await ownerClient.PostAsync($"{memberRoute}/suspend", null))
            {
                Assert.Equal(HttpStatusCode.NoContent, suspendResponse.StatusCode);
            }
            await db.Entry(targetMembership).ReloadAsync();
            Assert.Equal(MembershipStatus.Suspended, targetMembership.Status);

            using (var reactivateResponse = await ownerClient.PostAsync($"{memberRoute}/reactivate", null))
            {
                Assert.Equal(HttpStatusCode.NoContent, reactivateResponse.StatusCode);
            }
            await db.Entry(targetMembership).ReloadAsync();
            Assert.Equal(MembershipStatus.Active, targetMembership.Status);

            using (var revokeResponse = await ownerClient.PostAsync($"{memberRoute}/revoke", null))
            {
                Assert.Equal(HttpStatusCode.NoContent, revokeResponse.StatusCode);
            }
            await db.Entry(targetMembership).ReloadAsync();
            Assert.Equal(MembershipStatus.Revoked, targetMembership.Status);

            using (var reactivateRevokedResponse = await ownerClient.PostAsync($"{memberRoute}/reactivate", null))
            {
                Assert.Equal(HttpStatusCode.Conflict, reactivateRevokedResponse.StatusCode);
            }

            var selfRoute = $"/api/institutions/{InstitutionId}/members/{actingUserId}";
            using (var suspendLastOwnerResponse = await ownerClient.PostAsync($"{selfRoute}/suspend", null))
            {
                Assert.Equal(HttpStatusCode.Conflict, suspendLastOwnerResponse.StatusCode);
            }
            using (var revokeLastOwnerResponse = await ownerClient.PostAsync($"{selfRoute}/revoke", null))
            {
                Assert.Equal(HttpStatusCode.Conflict, revokeLastOwnerResponse.StatusCode);
            }
            using (var removeLastOwnerRoleResponse = await ownerClient.PutAsJsonAsync(
                $"{selfRoute}/roles", new { RoleIds = new[] { teacherRole.Id } }))
            {
                Assert.Equal(HttpStatusCode.Conflict, removeLastOwnerRoleResponse.StatusCode);
            }
        }
        finally
        {
            db.ChangeTracker.Clear();
            var targetAssignments = await db.UserInstitutionRoles
                .Where(item => item.UserId == targetUser.Id && item.InstitutionId == InstitutionId)
                .ToListAsync();
            db.UserInstitutionRoles.RemoveRange(targetAssignments);
            var targetMembership = await db.UserInstitutions.SingleOrDefaultAsync(item =>
                item.UserId == targetUser.Id && item.InstitutionId == InstitutionId);
            if (targetMembership is not null) db.UserInstitutions.Remove(targetMembership);
            await db.SaveChangesAsync();

            var persistedTargetUser = await users.FindByIdAsync(targetUser.Id);
            if (persistedTargetUser is not null) await users.DeleteAsync(persistedTargetUser);

            var currentActingAssignments = await db.UserInstitutionRoles
                .Where(item => item.UserId == actingUserId && item.InstitutionId == InstitutionId)
                .ToListAsync();
            db.UserInstitutionRoles.RemoveRange(currentActingAssignments);
            db.UserInstitutionRoles.Add(new UserInstitutionRole(actingUserId, InstitutionId, testOperatorRole.Id));
            var persistedActingMembership = await db.UserInstitutions.SingleAsync(item =>
                item.UserId == actingUserId && item.InstitutionId == InstitutionId);
            persistedActingMembership.ChangeLegacyRole("TestOperator");
            await db.SaveChangesAsync();
        }
    }
}
