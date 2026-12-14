using EduNation.Application.Abstractions.Persistence;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using EduNation.Application.Tests.Infrastructure;
using EduNation.Domain.Entities;
using EduNation.Infrastructure.Persistence;

namespace EduNation.Application.Tests.Integration;

public sealed class InstitutionMembershipAuthorizationTests : IClassFixture<CustomWebApplicationFactory>
{
    private static readonly Guid ActiveInstitutionId =
        Guid.Parse("00000000-0000-0000-0000-000000000001");

    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public InstitutionMembershipAuthorizationTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task InstitutionMember_ShouldOnlySeeOwnInstitution_AndCannotManageMembers()
    {
        Guid otherInstitutionId;

        using (var scope = _factory.Services.CreateScope())
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var otherInstitution = new Institution("Other Institution", $"OTH-{Guid.NewGuid():N}"[..8]);
            dbContext.Institutions.Add(otherInstitution);
            await dbContext.SaveChangesAsync();
            otherInstitutionId = otherInstitution.Id;
        }

        using (var listResponse = await _client.GetAsync("/api/institutions"))
        {
            Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
            using var document = JsonDocument.Parse(await listResponse.Content.ReadAsStringAsync());
            var institutions = document.RootElement.EnumerateArray().ToList();

            Assert.Single(institutions);
            Assert.Equal(
                ActiveInstitutionId,
                institutions[0].GetProperty("id").GetGuid());
        }

        using (var otherInstitutionResponse =
               await _client.GetAsync($"/api/institutions/{otherInstitutionId}"))
        {
            Assert.Equal(HttpStatusCode.NotFound, otherInstitutionResponse.StatusCode);
        }

        using (var usersResponse =
               await _client.GetAsync($"/api/institutions/{ActiveInstitutionId}/users"))
        {
            Assert.Equal(HttpStatusCode.Forbidden, usersResponse.StatusCode);
        }

        using var associationContent = JsonContent.Create(new
        {
            UserId = "some-user-id",
            Role = "SuperAdmin"
        });
        using var associationResponse = await _client.PostAsync(
            $"/api/institutions/{ActiveInstitutionId}/users",
            associationContent);

        Assert.Equal(HttpStatusCode.Forbidden, associationResponse.StatusCode);
    }

    [Fact]
    public async Task UserWithoutRequiredPermission_ShouldBeDeniedByBackendPolicy()
    {
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var membership = await dbContext.UserInstitutions.SingleAsync(item =>
            item.UserId == "integration-test-user" && item.InstitutionId == ActiveInstitutionId);
        var testOperatorRole = await dbContext.InstitutionRoles.SingleAsync(item =>
            item.InstitutionId == ActiveInstitutionId && item.NormalizedName == "TESTOPERATOR");
        var currentAssignment = await dbContext.UserInstitutionRoles.SingleAsync(item =>
            item.UserId == "integration-test-user" && item.InstitutionId == ActiveInstitutionId);
        var restrictedRole = new InstitutionRole(ActiveInstitutionId, "NoPermissions");
        dbContext.InstitutionRoles.Add(restrictedRole);
        dbContext.UserInstitutionRoles.Remove(currentAssignment);
        dbContext.UserInstitutionRoles.Add(new UserInstitutionRole(
            "integration-test-user", ActiveInstitutionId, restrictedRole.Id));
        dbContext.Entry(membership).Property(nameof(UserInstitution.Role)).CurrentValue = "NoPermissions";
        await dbContext.SaveChangesAsync();

        using var restrictedClient = _factory.CreateAuthenticatedClient("NoPermissions", ActiveInstitutionId);
        using var response = await restrictedClient.GetAsync("/api/students");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

        var restrictedAssignment = await dbContext.UserInstitutionRoles.SingleAsync(item =>
            item.UserId == "integration-test-user"
            && item.InstitutionId == ActiveInstitutionId
            && item.InstitutionRoleId == restrictedRole.Id);
        dbContext.UserInstitutionRoles.Remove(restrictedAssignment);
        dbContext.UserInstitutionRoles.Add(new UserInstitutionRole(
            "integration-test-user", ActiveInstitutionId, testOperatorRole.Id));
        dbContext.InstitutionRoles.Remove(restrictedRole);
        dbContext.Entry(membership).Property(nameof(UserInstitution.Role)).CurrentValue = "TestOperator";
        await dbContext.SaveChangesAsync();
    }

    [Fact]
    public async Task Owner_ShouldInviteMembers_ButCannotInviteAnotherOwner()
    {
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        var ownerMembership = await dbContext.UserInstitutions.SingleAsync(item =>
            item.UserId == "integration-test-user" && item.InstitutionId == ActiveInstitutionId);
        var studentRole = await dbContext.InstitutionRoles.SingleAsync(item =>
            item.InstitutionId == ActiveInstitutionId && item.NormalizedName == "STUDENT");
        var ownerRole = await dbContext.InstitutionRoles.SingleAsync(item =>
            item.InstitutionId == ActiveInstitutionId && item.NormalizedName == "OWNER");
        var teacherRole = await dbContext.InstitutionRoles.SingleAsync(item =>
            item.InstitutionId == ActiveInstitutionId && item.NormalizedName == "TEACHER");
        var testOperatorRole = await dbContext.InstitutionRoles.SingleAsync(item =>
            item.InstitutionId == ActiveInstitutionId && item.NormalizedName == "TESTOPERATOR");
        var currentAssignment = await dbContext.UserInstitutionRoles.SingleAsync(item =>
            item.UserId == "integration-test-user"
            && item.InstitutionId == ActiveInstitutionId
            && item.InstitutionRoleId == testOperatorRole.Id);

        dbContext.UserInstitutionRoles.Remove(currentAssignment);
        dbContext.UserInstitutionRoles.Add(new UserInstitutionRole("integration-test-user", ActiveInstitutionId, ownerRole.Id));
        dbContext.Entry(ownerMembership).Property(nameof(UserInstitution.Role)).CurrentValue = "Owner";
        await dbContext.SaveChangesAsync();

        using var ownerClient = _factory.CreateAuthenticatedClient("Owner", ActiveInstitutionId);

        using (var learnerPermissionResponse = await ownerClient.PutAsJsonAsync(
                   $"/api/institutions/{ActiveInstitutionId}/roles/{studentRole.Id}/permissions",
                   new { PermissionCodes = new[] { "grades.read" } }))
        {
            Assert.Equal(HttpStatusCode.BadRequest, learnerPermissionResponse.StatusCode);
        }

        using (var teacherPermissionResponse = await ownerClient.PutAsJsonAsync(
                   $"/api/institutions/{ActiveInstitutionId}/roles/{teacherRole.Id}/permissions",
                   new { PermissionCodes = new[] { "grades.read" } }))
        {
            Assert.Equal(HttpStatusCode.BadRequest, teacherPermissionResponse.StatusCode);
        }

        using (var usersResponse = await ownerClient.GetAsync(
                   $"/api/institutions/{ActiveInstitutionId}/users"))
        {
            var responseBody = await usersResponse.Content.ReadAsStringAsync();
            Assert.True(usersResponse.StatusCode == HttpStatusCode.OK, responseBody);
        }

        var ownerPermissionCodes = await dbContext.InstitutionRolePermissions
            .Where(item => item.InstitutionId == ActiveInstitutionId && item.InstitutionRoleId == ownerRole.Id)
            .Select(item => item.PermissionCode)
            .ToListAsync();
        using (var protectedPermissionResponse = await ownerClient.PutAsJsonAsync(
                   $"/api/institutions/{ActiveInstitutionId}/roles/{ownerRole.Id}/permissions",
                   new { PermissionCodes = ownerPermissionCodes.Where(code => code != "institution.settings.manage").ToArray() }))
        {
            Assert.Equal(HttpStatusCode.Conflict, protectedPermissionResponse.StatusCode);
        }

        using (var ownerInvitation = JsonContent.Create(new
               {
                   Email = $"owner-{Guid.NewGuid():N}@edunation.test",
                   RoleId = ownerRole.Id
               }))
        using (var ownerInvitationResponse = await ownerClient.PostAsync(
                   $"/api/institutions/{ActiveInstitutionId}/invitations",
                   ownerInvitation))
        {
            Assert.Equal(HttpStatusCode.Forbidden, ownerInvitationResponse.StatusCode);
        }

        var revokedEmail = $"revoked-{Guid.NewGuid():N}@edunation.test";
        using (var revokedInvitationResponse = await ownerClient.PostAsJsonAsync(
                   $"/api/institutions/{ActiveInstitutionId}/invitations",
                   new { Email = revokedEmail, RoleId = teacherRole.Id }))
        {
            var revokedBody = await revokedInvitationResponse.Content.ReadAsStringAsync();
            Assert.True(revokedInvitationResponse.StatusCode == HttpStatusCode.Created, revokedBody);
            using var revokedDocument = JsonDocument.Parse(revokedBody);
            var revokedInvitationId = revokedDocument.RootElement.GetProperty("id").GetGuid();

            using var revokeResponse = await ownerClient.DeleteAsync(
                $"/api/institutions/{ActiveInstitutionId}/invitations/{revokedInvitationId}");
            Assert.Equal(HttpStatusCode.NoContent, revokeResponse.StatusCode);

            var queuedMessage = await dbContext.EmailOutboxMessages.SingleAsync(
                item => item.RelatedEntityId == revokedInvitationId);
            Assert.NotNull(queuedMessage.DeadLetteredAt);
            Assert.Contains("revoked", queuedMessage.LastError, StringComparison.OrdinalIgnoreCase);
        }
        var invitedEmail = $"teacher-{Guid.NewGuid():N}@edunation.test";
        string invitationToken;
        using (var invitationContent = JsonContent.Create(new
               {
                   Email = invitedEmail,
                   RoleId = teacherRole.Id
               }))
        using (var invitationResponse = await ownerClient.PostAsync(
                   $"/api/institutions/{ActiveInstitutionId}/invitations",
                   invitationContent))
        {
            var responseBody = await invitationResponse.Content.ReadAsStringAsync();
            Assert.True(invitationResponse.StatusCode == HttpStatusCode.Created, responseBody);
            using var document = JsonDocument.Parse(responseBody);
            Assert.True(document.RootElement.GetProperty("emailQueued").GetBoolean());
            Assert.False(document.RootElement.TryGetProperty("token", out _));
            invitationToken = await EmailOutboxTestHelper.GetInvitationTokenAsync(
                _factory.Services, dbContext, invitedEmail);
        }

        using var anonymousClient = _factory.CreateAnonymousClient();
        using var acceptResponse = await anonymousClient.PostAsJsonAsync(
            $"/api/invitations/accept?institutionId={ActiveInstitutionId}",
            new { Token = invitationToken, Password = "TestPassword123!" });
        var acceptBody = await acceptResponse.Content.ReadAsStringAsync();
        Assert.True(acceptResponse.StatusCode == HttpStatusCode.OK, acceptBody);

        using (var duplicateAcceptResponse = await anonymousClient.PostAsJsonAsync(
                   $"/api/invitations/accept?institutionId={ActiveInstitutionId}",
                   new { Token = invitationToken, Password = "TestPassword123!" }))
        {
            Assert.Equal(HttpStatusCode.BadRequest, duplicateAcceptResponse.StatusCode);
        }

        var targetUser = await userManager.FindByEmailAsync(invitedEmail);
        Assert.NotNull(targetUser);
        Assert.True(targetUser!.EmailConfirmed);

        using var loginRequest = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
        {
            Content = JsonContent.Create(new { Email = invitedEmail, Password = "TestPassword123!" })
        };
        loginRequest.Headers.Add("X-Institution-Id", ActiveInstitutionId.ToString());
        using (var loginResponse = await anonymousClient.SendAsync(loginRequest))
        {
            var loginBody = await loginResponse.Content.ReadAsStringAsync();
            Assert.True(loginResponse.StatusCode == HttpStatusCode.OK, loginBody);
        }

        var targetMembership = await dbContext.UserInstitutions.SingleAsync(item =>
            item.UserId == targetUser.Id && item.InstitutionId == ActiveInstitutionId);
        Assert.Equal("Teacher", targetMembership.Role);

        Assert.True(await dbContext.UserInstitutionRoles.AnyAsync(item =>
            item.UserId == targetUser.Id
            && item.InstitutionId == ActiveInstitutionId
            && item.InstitutionRoleId == teacherRole.Id));

        var invitation = await dbContext.InstitutionInvitations.SingleAsync(item =>
            item.TokenHash == Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
                System.Text.Encoding.UTF8.GetBytes(invitationToken))));
        dbContext.InstitutionInvitations.Remove(invitation);
        dbContext.UserInstitutions.Remove(targetMembership);
        var ownerAssignment = await dbContext.UserInstitutionRoles.SingleAsync(item =>
            item.UserId == "integration-test-user"
            && item.InstitutionId == ActiveInstitutionId
            && item.InstitutionRoleId == ownerRole.Id);
        dbContext.UserInstitutionRoles.Remove(ownerAssignment);
        dbContext.UserInstitutionRoles.Add(new UserInstitutionRole("integration-test-user", ActiveInstitutionId, testOperatorRole.Id));
        dbContext.Entry(ownerMembership).Property(nameof(UserInstitution.Role)).CurrentValue = "TestOperator";
        await userManager.DeleteAsync(targetUser);
        await dbContext.SaveChangesAsync();
    }
    [Fact]
    public async Task Owner_ShouldManageMemberRolesAndLifecycle_WhileProtectingTheLastOwner()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();

        var actingUserId = "integration-test-user";
        var actingMembership = await db.UserInstitutions.SingleAsync(item =>
            item.UserId == actingUserId && item.InstitutionId == ActiveInstitutionId);
        var ownerRole = await db.InstitutionRoles.SingleAsync(item =>
            item.InstitutionId == ActiveInstitutionId && item.NormalizedName == "OWNER");
        var testOperatorRole = await db.InstitutionRoles.SingleAsync(item =>
            item.InstitutionId == ActiveInstitutionId && item.NormalizedName == "TESTOPERATOR");
        var teacherRole = await db.InstitutionRoles.SingleAsync(item =>
            item.InstitutionId == ActiveInstitutionId && item.NormalizedName == "TEACHER");
        var studentRole = await db.InstitutionRoles.SingleAsync(item =>
            item.InstitutionId == ActiveInstitutionId && item.NormalizedName == "STUDENT");

        var actingAssignments = await db.UserInstitutionRoles
            .Where(item => item.UserId == actingUserId && item.InstitutionId == ActiveInstitutionId)
            .ToListAsync();
        db.UserInstitutionRoles.RemoveRange(actingAssignments);
        db.UserInstitutionRoles.Add(new UserInstitutionRole(actingUserId, ActiveInstitutionId, ownerRole.Id));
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

        db.UserInstitutions.Add(new UserInstitution(targetUser.Id, ActiveInstitutionId, studentRole.Name));
        db.UserInstitutionRoles.Add(new UserInstitutionRole(targetUser.Id, ActiveInstitutionId, studentRole.Id));
        await db.SaveChangesAsync();

        try
        {
            using var ownerClient = _factory.CreateAuthenticatedClient("Owner", ActiveInstitutionId);
            using (var memberListResponse = await ownerClient.GetAsync($"/api/institutions/{ActiveInstitutionId}/users"))
            {
                var memberListBody = await memberListResponse.Content.ReadAsStringAsync();
                Assert.True(memberListResponse.StatusCode == HttpStatusCode.OK, memberListBody);
                using var memberListJson = JsonDocument.Parse(await memberListResponse.Content.ReadAsStringAsync());
                var listedTarget = memberListJson.RootElement.EnumerateArray()
                    .Single(item => item.GetProperty("userId").GetString() == targetUser.Id);
                Assert.Equal(targetEmail, listedTarget.GetProperty("email").GetString());
                Assert.Equal("Active", listedTarget.GetProperty("status").GetString());
                Assert.Contains(listedTarget.GetProperty("roles").EnumerateArray(),
                    item => item.GetString() == "Student");
            }

            var invitationEmail = $"invite-{Guid.NewGuid():N}@edunation.test";
            using var invitationResponse = await ownerClient.PostAsJsonAsync(
                $"/api/institutions/{ActiveInstitutionId}/invitations",
                new { Email = invitationEmail, RoleId = teacherRole.Id });
            Assert.Equal(HttpStatusCode.Created, invitationResponse.StatusCode);
            using var invitationJson = JsonDocument.Parse(await invitationResponse.Content.ReadAsStringAsync());
            var invitationId = invitationJson.RootElement.GetProperty("id").GetGuid();
            Assert.True(invitationJson.RootElement.GetProperty("emailQueued").GetBoolean());

            using (var invitationsResponse = await ownerClient.GetAsync(
                $"/api/institutions/{ActiveInstitutionId}/invitations"))
            {
                var invitationsBody = await invitationsResponse.Content.ReadAsStringAsync();
                Assert.True(invitationsResponse.StatusCode == HttpStatusCode.OK, invitationsBody);
                using var invitationsJson = JsonDocument.Parse(await invitationsResponse.Content.ReadAsStringAsync());
                var listedInvitation = invitationsJson.RootElement.EnumerateArray()
                    .Single(item => item.GetProperty("id").GetGuid() == invitationId);
                Assert.Equal(invitationEmail.ToUpperInvariant(), listedInvitation.GetProperty("email").GetString());
                Assert.Equal("Pending", listedInvitation.GetProperty("status").GetString());
            }

            using (var revokeInvitationResponse = await ownerClient.DeleteAsync(
                $"/api/institutions/{ActiveInstitutionId}/invitations/{invitationId}"))
            {
                Assert.Equal(HttpStatusCode.NoContent, revokeInvitationResponse.StatusCode);
            }
            var memberRoute = $"/api/institutions/{ActiveInstitutionId}/members/{targetUser.Id}";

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
                item.UserId == targetUser.Id && item.InstitutionId == ActiveInstitutionId);
            await db.Entry(targetMembership).ReloadAsync();
            Assert.Equal("Teacher", targetMembership.Role);
            Assert.True(await db.UserInstitutionRoles.AnyAsync(item =>
                item.UserId == targetUser.Id
                && item.InstitutionId == ActiveInstitutionId
                && item.InstitutionRoleId == teacherRole.Id));

            using (var multipleRolesResponse = await ownerClient.PutAsJsonAsync(
                $"{memberRoute}/roles", new { RoleIds = new[] { teacherRole.Id, studentRole.Id } }))
            {
                Assert.Equal(HttpStatusCode.BadRequest, multipleRolesResponse.StatusCode);
            }
            Assert.Equal(1, await db.UserInstitutionRoles.CountAsync(item =>
                item.UserId == targetUser.Id && item.InstitutionId == ActiveInstitutionId));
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

            var memberAuditEntries = await db.AuditLogs.AsNoTracking()
                .Where(item => item.InstitutionId == ActiveInstitutionId
                    && item.EntityId == targetUser.Id)
                .ToListAsync();
            Assert.Contains(memberAuditEntries, item =>
                item.EntityType == nameof(UserInstitutionRole) && item.Action == "Created");
            Assert.Contains(memberAuditEntries, item =>
                item.EntityType == nameof(UserInstitutionRole) && item.Action == "Deleted");
            Assert.Contains(memberAuditEntries, item =>
                item.EntityType == nameof(UserInstitution)
                && item.Action == "Updated"
                && item.ChangedFields.Contains("Status", StringComparison.Ordinal));
            var actorAuditEntries = memberAuditEntries.Where(item => item.ActorUserId == actingUserId).ToList();
            Assert.NotEmpty(actorAuditEntries);
            Assert.Contains(actorAuditEntries, item => item.EntityType == nameof(UserInstitutionRole) && item.Action == "Created");
            Assert.Contains(actorAuditEntries, item => item.EntityType == nameof(UserInstitutionRole) && item.Action == "Deleted");
            Assert.Contains(actorAuditEntries, item => item.EntityType == nameof(UserInstitution) && item.ChangedFields.Contains("Status", StringComparison.Ordinal));
            var selfRoute = $"/api/institutions/{ActiveInstitutionId}/members/{actingUserId}";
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
            using (var keepOwnerRoleResponse = await ownerClient.PutAsJsonAsync(
                $"{selfRoute}/roles", new { RoleIds = new[] { ownerRole.Id } }))
            {
                Assert.Equal(HttpStatusCode.NoContent, keepOwnerRoleResponse.StatusCode);
            }
        }
        finally
        {
            db.ChangeTracker.Clear();
            var targetAssignments = await db.UserInstitutionRoles
                .Where(item => item.UserId == targetUser.Id && item.InstitutionId == ActiveInstitutionId)
                .ToListAsync();
            db.UserInstitutionRoles.RemoveRange(targetAssignments);
            var targetMembership = await db.UserInstitutions.SingleOrDefaultAsync(item =>
                item.UserId == targetUser.Id && item.InstitutionId == ActiveInstitutionId);
            if (targetMembership is not null) db.UserInstitutions.Remove(targetMembership);
            await db.SaveChangesAsync();

            var persistedTargetUser = await users.FindByIdAsync(targetUser.Id);
            if (persistedTargetUser is not null) await users.DeleteAsync(persistedTargetUser);

            var currentActingAssignments = await db.UserInstitutionRoles
                .Where(item => item.UserId == actingUserId && item.InstitutionId == ActiveInstitutionId)
                .ToListAsync();
            db.UserInstitutionRoles.RemoveRange(currentActingAssignments);
            db.UserInstitutionRoles.Add(new UserInstitutionRole(actingUserId, ActiveInstitutionId, testOperatorRole.Id));
            var persistedActingMembership = await db.UserInstitutions.SingleAsync(item =>
                item.UserId == actingUserId && item.InstitutionId == ActiveInstitutionId);
            persistedActingMembership.ChangeLegacyRole("TestOperator");
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    public async Task Owner_CanAtomicallyTransferOwnershipToAnotherActiveMember()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        const string actingUserId = "integration-test-user";
        var actingMembership = await db.UserInstitutions.SingleAsync(item =>
            item.UserId == actingUserId && item.InstitutionId == ActiveInstitutionId);
        var ownerRole = await db.InstitutionRoles.SingleAsync(item =>
            item.InstitutionId == ActiveInstitutionId && item.NormalizedName == "OWNER");
        var adminRole = await db.InstitutionRoles.SingleAsync(item =>
            item.InstitutionId == ActiveInstitutionId && item.NormalizedName == "ADMIN");
        var testOperatorRole = await db.InstitutionRoles.SingleAsync(item =>
            item.InstitutionId == ActiveInstitutionId && item.NormalizedName == "TESTOPERATOR");
        var currentAssignments = await db.UserInstitutionRoles
            .Where(item => item.UserId == actingUserId && item.InstitutionId == ActiveInstitutionId)
            .ToListAsync();
        db.UserInstitutionRoles.RemoveRange(currentAssignments);
        db.UserInstitutionRoles.Add(new UserInstitutionRole(actingUserId, ActiveInstitutionId, ownerRole.Id));
        actingMembership.ChangeLegacyRole(ownerRole.Name);
        actingMembership.SetPreviousRoleId(null);

        var email = $"successor-{Guid.NewGuid():N}@edunation.test";
        var successor = new IdentityUser { UserName = email, Email = email, EmailConfirmed = true };
        var created = await users.CreateAsync(successor, "TestPassword123!");
        Assert.True(created.Succeeded, string.Join("; ", created.Errors.Select(error => error.Description)));
        db.UserInstitutions.Add(new UserInstitution(successor.Id, ActiveInstitutionId, testOperatorRole.Name));
        db.UserInstitutionRoles.Add(new UserInstitutionRole(successor.Id, ActiveInstitutionId, testOperatorRole.Id));
        await db.SaveChangesAsync();

        try
        {
            using var ownerClient = _factory.CreateAuthenticatedClient("Owner", ActiveInstitutionId);
            using var response = await ownerClient.PostAsJsonAsync(
                $"/api/institutions/{ActiveInstitutionId}/members/ownership/transfer",
                new { TargetUserId = successor.Id });
            var body = await response.Content.ReadAsStringAsync();
            Assert.True(response.StatusCode == HttpStatusCode.NoContent, body);

            await db.Entry(actingMembership).ReloadAsync();
            var successorMembership = await db.UserInstitutions.SingleAsync(item =>
                item.UserId == successor.Id && item.InstitutionId == ActiveInstitutionId);
            await db.Entry(successorMembership).ReloadAsync();
            Assert.Equal("Admin", actingMembership.Role);
            Assert.Equal("Owner", successorMembership.Role);
            Assert.Equal(testOperatorRole.Id, successorMembership.PreviousRoleId);
            Assert.False(await db.UserInstitutionRoles.AnyAsync(item =>
                item.UserId == actingUserId && item.InstitutionId == ActiveInstitutionId
                && item.InstitutionRoleId == ownerRole.Id));
            Assert.True(await db.UserInstitutionRoles.AnyAsync(item =>
                item.UserId == successor.Id && item.InstitutionId == ActiveInstitutionId
                && item.InstitutionRoleId == ownerRole.Id));

            Assert.Equal(1, await db.UserInstitutionRoles.CountAsync(item =>
                item.UserId == actingUserId && item.InstitutionId == ActiveInstitutionId));
            Assert.Equal(1, await db.UserInstitutionRoles.CountAsync(item =>
                item.UserId == successor.Id && item.InstitutionId == ActiveInstitutionId));
            using var formerOwnerResponse = await ownerClient.PostAsJsonAsync(
                $"/api/institutions/{ActiveInstitutionId}/members/ownership/transfer",
                new { TargetUserId = actingUserId });
            Assert.Equal(HttpStatusCode.Unauthorized, formerOwnerResponse.StatusCode);

            using var formerAdminClient = _factory.CreateAuthenticatedClient("Admin", ActiveInstitutionId);
            using var formerAdminResponse = await formerAdminClient.PostAsJsonAsync(
                $"/api/institutions/{ActiveInstitutionId}/members/ownership/transfer",
                new { TargetUserId = actingUserId });
            Assert.Equal(HttpStatusCode.Forbidden, formerAdminResponse.StatusCode);
            var memberManagement = _factory.Services.GetRequiredService<IInstitutionMemberManagementService>();
            var transferBack = await memberManagement.TransferOwnershipAsync(
                ActiveInstitutionId, successor.Id, actingUserId, CancellationToken.None);
            Assert.Equal(MemberManagementStatus.Success, transferBack);
            await db.Entry(actingMembership).ReloadAsync();
            await db.Entry(successorMembership).ReloadAsync();
            Assert.Equal("Owner", actingMembership.Role);
            Assert.Equal("TestOperator", successorMembership.Role);
            Assert.Null(successorMembership.PreviousRoleId);
            Assert.Equal(1, await db.UserInstitutionRoles.CountAsync(item =>
                item.UserId == actingUserId && item.InstitutionId == ActiveInstitutionId));
            Assert.Equal(1, await db.UserInstitutionRoles.CountAsync(item =>
                item.UserId == successor.Id && item.InstitutionId == ActiveInstitutionId));
            Assert.True(await db.UserInstitutionRoles.AnyAsync(item =>
                item.UserId == actingUserId && item.InstitutionId == ActiveInstitutionId
                && item.InstitutionRoleId == ownerRole.Id));
            Assert.True(await db.UserInstitutionRoles.AnyAsync(item =>
                item.UserId == successor.Id && item.InstitutionId == ActiveInstitutionId
                && item.InstitutionRoleId == testOperatorRole.Id));
            Assert.Equal(adminRole.Id, actingMembership.PreviousRoleId);
        }
        finally
        {
            db.ChangeTracker.Clear();
            var successorAssignments = await db.UserInstitutionRoles
                .Where(item => item.UserId == successor.Id && item.InstitutionId == ActiveInstitutionId)
                .ToListAsync();
            db.UserInstitutionRoles.RemoveRange(successorAssignments);
            var successorMembership = await db.UserInstitutions.SingleOrDefaultAsync(item =>
                item.UserId == successor.Id && item.InstitutionId == ActiveInstitutionId);
            if (successorMembership is not null) db.UserInstitutions.Remove(successorMembership);
            await db.SaveChangesAsync();
            var persistedSuccessor = await users.FindByIdAsync(successor.Id);
            if (persistedSuccessor is not null) await users.DeleteAsync(persistedSuccessor);

            var actingAssignments = await db.UserInstitutionRoles
                .Where(item => item.UserId == actingUserId && item.InstitutionId == ActiveInstitutionId)
                .ToListAsync();
            db.UserInstitutionRoles.RemoveRange(actingAssignments);
            db.UserInstitutionRoles.Add(new UserInstitutionRole(actingUserId, ActiveInstitutionId, testOperatorRole.Id));
            var persistedActingMembership = await db.UserInstitutions.SingleAsync(item =>
                item.UserId == actingUserId && item.InstitutionId == ActiveInstitutionId);
            persistedActingMembership.ChangeLegacyRole(testOperatorRole.Name);
            persistedActingMembership.SetPreviousRoleId(null);
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    public async Task Owner_CanUpdateInstitutionProfile_AndChangesAreAudited()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var membership = await db.UserInstitutions.SingleAsync(item =>
            item.UserId == "integration-test-user" && item.InstitutionId == ActiveInstitutionId);
        var originalRole = await db.InstitutionRoles.SingleAsync(item =>
            item.InstitutionId == ActiveInstitutionId && item.NormalizedName == "TESTOPERATOR");
        var ownerRole = await db.InstitutionRoles.SingleAsync(item =>
            item.InstitutionId == ActiveInstitutionId && item.NormalizedName == "OWNER");
        var originalAssignments = await db.UserInstitutionRoles
            .Where(item => item.UserId == membership.UserId && item.InstitutionId == ActiveInstitutionId)
            .ToListAsync();
        db.UserInstitutionRoles.RemoveRange(originalAssignments);
        db.UserInstitutionRoles.Add(new UserInstitutionRole(membership.UserId, ActiveInstitutionId, ownerRole.Id));
        membership.ChangeLegacyRole(ownerRole.Name);
        await db.SaveChangesAsync();

        try
        {
            using var ownerClient = _factory.CreateAuthenticatedClient("Owner", ActiveInstitutionId);
            using var updateResponse = await ownerClient.PutAsJsonAsync(
                $"/api/institutions/{ActiveInstitutionId}",
                new
                {
                    Name = "Updated Integration School",
                    ContactEmail = "contact@example.test",
                    Phone = "+1 809 555 0101",
                    Website = "https://school.example.test",
                    Address = "10 Main Street",
                    City = "Santo Domingo Este",
                    Province = "Santo Domingo",
                    Country = "Dominican Republic"
                });
            var updateBody = await updateResponse.Content.ReadAsStringAsync();
            Assert.True(updateResponse.StatusCode == HttpStatusCode.OK, updateBody);
            using var updated = JsonDocument.Parse(updateBody);
            Assert.Equal("Updated Integration School", updated.RootElement.GetProperty("name").GetString());
            Assert.Equal("contact@example.test", updated.RootElement.GetProperty("contactEmail").GetString());

            var ownerAssignment = await db.UserInstitutionRoles.SingleAsync(item =>
                item.UserId == membership.UserId && item.InstitutionId == ActiveInstitutionId
                && item.InstitutionRoleId == ownerRole.Id);
            db.UserInstitutionRoles.Remove(ownerAssignment);
            db.UserInstitutionRoles.Add(new UserInstitutionRole(membership.UserId, ActiveInstitutionId, originalRole.Id));
            membership.ChangeLegacyRole(originalRole.Name);
            await db.SaveChangesAsync();

            using var restrictedClient = _factory.CreateAuthenticatedClient("TestOperator", ActiveInstitutionId);
            using var deniedResponse = await restrictedClient.PutAsJsonAsync(
                $"/api/institutions/{ActiveInstitutionId}",
                new { Name = "Should Not Change" });
            Assert.Equal(HttpStatusCode.Forbidden, deniedResponse.StatusCode);

            var auditEntry = await db.AuditLogs.AsNoTracking().SingleAsync(item =>
                item.InstitutionId == ActiveInstitutionId
                && item.EntityType == nameof(Institution)
                && item.EntityId == ActiveInstitutionId.ToString()
                && item.Action == "Updated");
            Assert.Contains("Name", auditEntry.ChangedFields);
            Assert.Contains("[redacted]", auditEntry.ChangedFields);
        }
        finally
        {
            db.ChangeTracker.Clear();
            var currentAssignments = await db.UserInstitutionRoles
                .Where(item => item.UserId == membership.UserId && item.InstitutionId == ActiveInstitutionId)
                .ToListAsync();
            db.UserInstitutionRoles.RemoveRange(currentAssignments);
            db.UserInstitutionRoles.Add(new UserInstitutionRole(membership.UserId, ActiveInstitutionId, originalRole.Id));
            var persistedMembership = await db.UserInstitutions.SingleAsync(item =>
                item.UserId == membership.UserId && item.InstitutionId == ActiveInstitutionId);
            persistedMembership.ChangeLegacyRole(originalRole.Name);
            var institution = await db.Institutions.SingleAsync(item => item.Id == ActiveInstitutionId);
            institution.UpdateProfile("Integration Test Institution", null, null, null, null, null, null, null);
            await db.SaveChangesAsync();
        }
    }
}
