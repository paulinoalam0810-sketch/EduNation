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
        Assert.False(targetUser!.EmailConfirmed);

        using (var loginResponse = await anonymousClient.PostAsJsonAsync(
                   "/api/auth/login",
                   new { Email = invitedEmail, Password = "TestPassword123!" }))
        {
            Assert.Equal(HttpStatusCode.Unauthorized, loginResponse.StatusCode);
        }

        var confirmationToken = await userManager.GenerateEmailConfirmationTokenAsync(targetUser);
        using (var confirmationResponse = await anonymousClient.PostAsJsonAsync(
                   "/api/auth/email/confirm",
                   new { UserId = targetUser.Id, Token = confirmationToken }))
        {
            var confirmationBody = await confirmationResponse.Content.ReadAsStringAsync();
            Assert.True(confirmationResponse.StatusCode == HttpStatusCode.NoContent, $"Status {confirmationResponse.StatusCode}: {confirmationBody}");
        }

        await dbContext.Entry(targetUser).ReloadAsync();
        Assert.True(targetUser.EmailConfirmed);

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
}
