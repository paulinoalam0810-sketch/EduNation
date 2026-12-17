using EduNation.Application.Abstractions.Tenancy;
using EduNation.Domain.Entities;
using EduNation.Infrastructure.Persistence;
using EduNation.Infrastructure.Persistence.Interceptors;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.Text.Json;


var apply = args.Contains("--apply", StringComparer.OrdinalIgnoreCase);
if (args.Any(x => x is not "--apply" and not "--help"))
    throw new ArgumentException("Supported arguments: --help or --apply.");
if (args.Contains("--help", StringComparer.OrdinalIgnoreCase))
{
    Console.WriteLine("Transactional rotation of the seven EduNation demo access identities. Default is read-only; --apply commits the rotation.");
    return;
}
if (!string.Equals(Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT"), "DemoSeed", StringComparison.OrdinalIgnoreCase))
    throw new InvalidOperationException("ASPNETCORE_ENVIRONMENT must be exactly DemoSeed.");

var connectionString = Environment.GetEnvironmentVariable("EDUNATION_ACCOUNT_ROTATION_CONNECTION")
    ?? throw new InvalidOperationException("EDUNATION_ACCOUNT_ROTATION_CONNECTION is required.");
var builder = new SqlConnectionStringBuilder(connectionString);
if (builder.IntegratedSecurity || string.IsNullOrWhiteSpace(builder.UserID)
    || string.IsNullOrWhiteSpace(builder.Password) || !builder.Encrypt || builder.TrustServerCertificate
    || !builder.DataSource.EndsWith(".public.databaseasp.net", StringComparison.OrdinalIgnoreCase)
    || string.IsNullOrWhiteSpace(builder.InitialCatalog))
    throw new InvalidOperationException("Refusing to run without the encrypted, certificate-validated MonsterASP migration connection.");

var accounts = new[]
{
    new Account("superadmin", "superadmin@access.edunation.test", "superadmin@access.edunation.test"),
    new Account("owner", "owner@access.edunation.test", "owner@access.edunation.test"),
    new Account("admin", "admin@access.edunation.test", "admin@access.edunation.test"),
    new Account("coordinator", "coordinator@access.edunation.test", "coordinator@access.edunation.test"),
    new Account("teacher", "teacher@access.edunation.test", "teacher@access.edunation.test"),
    new Account("student", "student@access.edunation.test", "student@access.edunation.test"),
    new Account("tutor", "guardian@access.edunation.test", "tutor@access.edunation.test")
};

var passwords = new Dictionary<string, string>(StringComparer.Ordinal);
if (apply)
{
    var json = Environment.GetEnvironmentVariable("EDUNATION_ACCOUNT_ROTATION_PASSWORDS_JSON")
        ?? throw new InvalidOperationException("The seven new account passwords are required.");
    passwords = JsonSerializer.Deserialize<Dictionary<string, string>>(json)
        ?? throw new InvalidOperationException("Invalid password map.");
    if (passwords.Count != accounts.Length
        || accounts.Any(a => !passwords.TryGetValue(a.Key, out var p) || !IsStrong(p))
        || accounts.Select(a => passwords[a.Key]).Distinct(StringComparer.Ordinal).Count() != accounts.Length)
        throw new InvalidOperationException("Supply seven distinct strong passwords.");
}

await using var connection = new SqlConnection(connectionString);
await connection.OpenAsync();
await using var provider = CreateProvider(connection);
await using var scope = provider.CreateAsyncScope();
var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();

await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync();
await db.Database.UseTransactionAsync(transaction);
await ExecuteAsync(connection, transaction, "ALTER SECURITY POLICY [Security].[TenantIsolationPolicy] WITH (STATE = OFF);");

var oldUsers = new Dictionary<string, IdentityUser>(StringComparer.Ordinal);
foreach (var account in accounts)
{
    var oldUser = await userManager.FindByEmailAsync(account.OldEmail)
        ?? throw new InvalidOperationException($"Expected existing account was not found: {account.Key}.");
    oldUsers.Add(account.Key, oldUser);
}
foreach (var account in accounts)
{
    var existingTarget = await userManager.FindByEmailAsync(account.NewEmail);
    if (existingTarget is not null && existingTarget.Id != oldUsers[account.Key].Id)
        throw new InvalidOperationException($"Target email is already assigned to a different identity: {account.Key}.");
}
var oldIds = oldUsers.Values.Select(x => x.Id).ToArray();
var memberships = await db.UserInstitutions.IgnoreQueryFilters()
    .Where(x => oldIds.Contains(x.UserId)).ToListAsync();
var roleLinks = await db.UserInstitutionRoles.IgnoreQueryFilters()
    .Where(x => oldIds.Contains(x.UserId))
    .Select(x => new RoleLink(x.UserId, x.InstitutionId, x.InstitutionRoleId))
    .ToListAsync();
var ownerId = oldUsers["owner"].Id;
var ownerInstitutionCount = memberships.Count(x => x.UserId == ownerId);
if (ownerInstitutionCount == 0)
    throw new InvalidOperationException("The current Owner has no institutional memberships to transfer.");
if (!apply)
{
    Console.WriteLine("READ-ONLY CHECK PASSED.");
    Console.WriteLine($"Existing demo identities: {oldUsers.Count}; institutional memberships: {memberships.Count}; role assignments: {roleLinks.Count}; Owner institutions to transfer: {ownerInstitutionCount}.");
    Console.WriteLine("No database changes were made. Re-run with --apply to commit the atomic rotation.");
    await ExecuteAsync(connection, transaction, "ALTER SECURITY POLICY [Security].[TenantIsolationPolicy] WITH (STATE = ON);");
    await transaction.RollbackAsync();
    return;
}

try
{

    foreach (var account in accounts)
    {
        var oldUser = oldUsers[account.Key];
        var roles = await userManager.GetRolesAsync(oldUser);
        if (roles.Count > 0)
        {
            var removed = await userManager.RemoveFromRolesAsync(oldUser, roles);
            Ensure(removed, $"Could not remove old global roles for {account.Key}.");
        }

        var retiredEmail = $"retired-{oldUser.Id}@retired.edunation.invalid";
        oldUser.UserName = retiredEmail;
        oldUser.Email = retiredEmail;
        oldUser.EmailConfirmed = false;
        oldUser.PhoneNumber = null;
        oldUser.PhoneNumberConfirmed = false;
        oldUser.TwoFactorEnabled = false;
        oldUser.LockoutEnabled = true;
        oldUser.LockoutEnd = DateTimeOffset.MaxValue;
        oldUser.SecurityStamp = Guid.NewGuid().ToString("N");
        oldUser.ConcurrencyStamp = Guid.NewGuid().ToString("N");
        Ensure(await userManager.UpdateAsync(oldUser), $"Could not archive old identity {account.Key}.");
    }

    var newIds = new Dictionary<string, string>(StringComparer.Ordinal);
    foreach (var account in accounts)
    {
        var user = new IdentityUser
        {
            UserName = account.NewEmail,
            Email = account.NewEmail,
            EmailConfirmed = true,
            LockoutEnabled = true,
            TwoFactorEnabled = false
        };
        Ensure(await userManager.CreateAsync(user, passwords[account.Key]), $"Could not create replacement identity {account.Key}.");
        newIds.Add(account.Key, user.Id);
    }

    var superAdminRole = await scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>()
        .FindByNameAsync("SuperAdmin");
    if (superAdminRole is null)
        throw new InvalidOperationException("The global SuperAdmin role is missing.");
    Ensure(await userManager.AddToRoleAsync(await userManager.FindByIdAsync(newIds["superadmin"])
        ?? throw new InvalidOperationException("Replacement SuperAdmin identity is missing."), "SuperAdmin"),
        "Could not assign the global SuperAdmin role.");

    db.ChangeTracker.Clear();
    foreach (var oldId in oldIds)
    {
        var deleted = await ExecuteAsync(connection, transaction,
            "DELETE FROM dbo.UserInstitutionRoles WHERE UserId=@oldId;",
            new SqlParameter("@oldId", oldId));
        var expected = roleLinks.Count(x => x.UserId == oldId);
        if (deleted != expected)
            throw new InvalidOperationException("Role assignment removal count mismatch.");
    }

    var movedMemberships = 0;
    foreach (var account in accounts)
    {
        var result = await ExecuteAsync(connection, transaction,
            "UPDATE dbo.UserInstitutions SET UserId=@newId WHERE UserId=@oldId;",
            new SqlParameter("@newId", newIds[account.Key]),
            new SqlParameter("@oldId", oldUsers[account.Key].Id));
        movedMemberships += result;
        var expected = memberships.Count(x => x.UserId == oldUsers[account.Key].Id);
        if (result != expected)
            throw new InvalidOperationException($"Membership transfer count mismatch for {account.Key}.");
    }

    var insertedRoleAssignments = 0;
    foreach (var link in roleLinks)
    {
        var key = accounts.Single(a => oldUsers[a.Key].Id == link.UserId).Key;
        var inserted = await ExecuteAsync(connection, transaction,
            "INSERT INTO dbo.UserInstitutionRoles (UserId, InstitutionId, InstitutionRoleId) VALUES (@userId, @institutionId, @roleId);",
            new SqlParameter("@userId", newIds[key]),
            new SqlParameter("@institutionId", link.InstitutionId),
            new SqlParameter("@roleId", link.RoleId));
        insertedRoleAssignments += inserted;
        if (inserted != 1)
            throw new InvalidOperationException("Role assignment transfer failed.");
    }

    var oldTutorEmail = accounts.Single(x => x.Key == "tutor").OldEmail;
    var newTutorEmail = accounts.Single(x => x.Key == "tutor").NewEmail;
    var profileCount = await ExecuteAsync(connection, transaction,
        "UPDATE dbo.Guardians SET Email=@newEmail WHERE Email=@oldEmail;",
        new SqlParameter("@newEmail", newTutorEmail),
        new SqlParameter("@oldEmail", oldTutorEmail));
    if (profileCount == 0)
        throw new InvalidOperationException("The existing Tutor/Guardian profile was not found; refusing to lose the academic profile link.");

    foreach (var account in accounts)
    {
        var oldId = oldUsers[account.Key].Id;
        var newId = newIds[account.Key];
        await ExecuteAsync(connection, transaction,
            "IF OBJECT_ID(N'dbo.InstitutionConversationParticipants', N'U') IS NOT NULL UPDATE dbo.InstitutionConversationParticipants SET UserId=@newId WHERE UserId=@oldId;",
            new SqlParameter("@newId", newId), new SqlParameter("@oldId", oldId));
        await ExecuteAsync(connection, transaction,
            "IF OBJECT_ID(N'dbo.InstitutionNotifications', N'U') IS NOT NULL UPDATE dbo.InstitutionNotifications SET RecipientUserId=@newId WHERE RecipientUserId=@oldId;",
            new SqlParameter("@newId", newId), new SqlParameter("@oldId", oldId));
        await ExecuteAsync(connection, transaction,
            "UPDATE dbo.RefreshTokens SET RevokedAt=COALESCE(RevokedAt,SYSUTCDATETIME()) WHERE UserId=@oldId;",
            new SqlParameter("@oldId", oldId));
    }

    db.ChangeTracker.Clear();
    var newOwnerMemberships = await db.UserInstitutions.IgnoreQueryFilters()
        .CountAsync(x => x.UserId == newIds["owner"]);
    if (newOwnerMemberships != ownerInstitutionCount)
        throw new InvalidOperationException("Owner institution transfer verification failed.");

    await ExecuteAsync(connection, transaction, """
        ALTER SECURITY POLICY [Security].[TenantIsolationPolicy] WITH (STATE = ON);
        """);
    foreach (var account in accounts)
    {
        if (await userManager.FindByEmailAsync(account.NewEmail) is null)
            throw new InvalidOperationException($"Replacement identity verification failed for {account.Key}.");
        var archivedIdentity = await userManager.FindByIdAsync(oldUsers[account.Key].Id);
        var expectedRetiredEmail = $"retired-{oldUsers[account.Key].Id}@retired.edunation.invalid";
        if (archivedIdentity is null || !string.Equals(archivedIdentity.Email, expectedRetiredEmail, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException($"Archived identity verification failed for {account.Key}.");
        if (!string.Equals(account.OldEmail, account.NewEmail, StringComparison.OrdinalIgnoreCase)
            && await userManager.FindByEmailAsync(account.OldEmail) is not null)
            throw new InvalidOperationException($"Previous email was not released for {account.Key}.");
    }
    await transaction.CommitAsync();

    Console.WriteLine("ACCOUNT ROTATION COMMITTED.");
    Console.WriteLine($"Replacement identities: {accounts.Length}; transferred memberships: {movedMemberships}; Owner institutions transferred: {newOwnerMemberships}; role assignments transferred: {insertedRoleAssignments}.");
    Console.WriteLine("Old identities are archived, locked, stripped of global roles, and have refresh tokens revoked. Historical audit/message/document actor references remain intact.");
    Console.WriteLine("New MFA enrollment is required at first sensitive sign-in; no old authenticator secrets were copied.");
}
catch
{
    await transaction.RollbackAsync();
    throw;
}
finally
{
    passwords.Clear();
}

static ServiceProvider CreateProvider(SqlConnection connection)
{
    var services = new ServiceCollection();
    services.AddLogging(builder => builder.SetMinimumLevel(LogLevel.Warning));
    services.AddDataProtection();
    services.AddScoped<ITenantContext>(_ => new RotationTenantContext());
    services.AddScoped<TenantSessionContextInterceptor>();
    services.AddDbContext<ApplicationDbContext>((provider, options) =>
    {
        options.UseSqlServer(connection);
        options.AddInterceptors(provider.GetRequiredService<TenantSessionContextInterceptor>());
    });
    services.AddIdentityCore<IdentityUser>()
        .AddRoles<IdentityRole>()
        .AddEntityFrameworkStores<ApplicationDbContext>();
    return services.BuildServiceProvider();
}

static async Task<int> ExecuteAsync(SqlConnection connection, SqlTransaction transaction, string sql, params SqlParameter[] parameters)
{
    await using var command = connection.CreateCommand();
    command.Transaction = transaction;
    command.CommandText = sql;
    command.Parameters.AddRange(parameters);
    return await command.ExecuteNonQueryAsync();
}

static void Ensure(IdentityResult result, string message)
{
    if (!result.Succeeded)
        throw new InvalidOperationException($"{message} {string.Join(", ", result.Errors.Select(x => x.Code))}");
}

static bool IsStrong(string? value)
    => !string.IsNullOrWhiteSpace(value) && value.Length >= 12
       && value.Any(char.IsUpper) && value.Any(char.IsLower)
       && value.Any(char.IsDigit) && value.Any(x => !char.IsLetterOrDigit(x));

sealed record Account(string Key, string OldEmail, string NewEmail);
sealed record RoleLink(string UserId, Guid InstitutionId, Guid RoleId);

sealed class RotationTenantContext : ITenantContext
{
    public Guid? InstitutionId => null;
    public string? UserId => "edunation-demo-account-rotation";
    public bool IsSuperAdmin => false;
    public IReadOnlyCollection<Guid> AllowedInstitutionIds => Array.Empty<Guid>();
}


