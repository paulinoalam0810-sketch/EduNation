using System.Security.Cryptography;
using System.Text;
using EduNation.Application.Abstractions.Persistence;
using EduNation.Domain.Entities;
using EduNation.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EduNation.Infrastructure.Services;

public sealed class SuperAdminBootstrapService : ISuperAdminBootstrapService
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<IdentityUser> _users;
    private readonly RoleManager<IdentityRole> _roles;

    public SuperAdminBootstrapService(
        ApplicationDbContext db,
        UserManager<IdentityUser> users,
        RoleManager<IdentityRole> roles)
    {
        _db = db;
        _users = users;
        _roles = roles;
    }

    public async Task<SuperAdminBootstrapResult> BootstrapAsync(
        string? configuredKey, string? bootstrapKey, string? email,
        string? password, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(configuredKey))
            return new(SuperAdminBootstrapStatus.Disabled);
        if (string.IsNullOrWhiteSpace(bootstrapKey) || !FixedTimeEquals(configuredKey, bootstrapKey))
            return new(SuperAdminBootstrapStatus.Unauthorized);
        if (string.IsNullOrWhiteSpace(email)
            || !new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(email)
            || string.IsNullOrWhiteSpace(password))
            return new(SuperAdminBootstrapStatus.InvalidRequest);

        var normalizedEmail = email.Trim();
        await using var transaction = await _db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable, cancellationToken);

        var role = await _roles.FindByNameAsync("SuperAdmin");
        if (role is not null && (await _users.GetUsersInRoleAsync("SuperAdmin")).Count > 0)
            return new(SuperAdminBootstrapStatus.Conflict);
        if (await _users.FindByEmailAsync(normalizedEmail) is not null)
            return new(SuperAdminBootstrapStatus.Conflict);

        if (role is null && !_db.Database.IsSqlServer())
        {
            var roleResult = await _roles.CreateAsync(new IdentityRole("SuperAdmin"));
            if (!roleResult.Succeeded)
                return new(SuperAdminBootstrapStatus.Failed,
                    Errors: roleResult.Errors.Select(error => new IdentityOperationError(error.Code, error.Description)).ToArray());
        }

        var user = new IdentityUser
        {
            UserName = normalizedEmail,
            Email = normalizedEmail,
            EmailConfirmed = true
        };
        var createResult = await _users.CreateAsync(user, password);
        if (!createResult.Succeeded)
            return new(SuperAdminBootstrapStatus.Failed,
                Errors: createResult.Errors.Select(error => new IdentityOperationError(error.Code, error.Description)).ToArray());

        if (_db.Database.IsSqlServer())
        {
            await _db.Database.ExecuteSqlInterpolatedAsync(
                $"EXEC [Security].[AssignSuperAdminRole] @UserId={user.Id}", cancellationToken);
        }
        else
        {
            var assignResult = await _users.AddToRoleAsync(user, "SuperAdmin");
            if (!assignResult.Succeeded)
                return new(SuperAdminBootstrapStatus.Failed,
                    Errors: assignResult.Errors.Select(error => new IdentityOperationError(error.Code, error.Description)).ToArray());
        }

        _db.SuperAdminAuditLogs.Add(new SuperAdminAuditLog(
            user.Id, null, "SuperAdminBootstrapped", "Initial deployment SuperAdmin account bootstrap."));
        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new(SuperAdminBootstrapStatus.Created, user.Id, user.Email);
    }

    private static bool FixedTimeEquals(string expected, string supplied)
    {
        var expectedBytes = Encoding.UTF8.GetBytes(expected);
        var suppliedBytes = Encoding.UTF8.GetBytes(supplied);
        return expectedBytes.Length == suppliedBytes.Length
            && CryptographicOperations.FixedTimeEquals(expectedBytes, suppliedBytes);
    }
}
