using System.Security.Cryptography;
using System.Text;
using EduNation.Domain.Entities;
using EduNation.Application.Abstractions.Persistence;
using EduNation.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EduNation.API.Security;

public sealed class RefreshTokenService : IRefreshTokenRevoker
{
    private readonly ApplicationDbContext _dbContext;

    public RefreshTokenService(ApplicationDbContext dbContext) => _dbContext = dbContext;

    public async Task<(string RawToken, RefreshToken Entity)> IssueAsync(
        string userId, string? ipAddress, CancellationToken cancellationToken, Guid? institutionId = null)
    {
        var rawToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
        var entity = new RefreshToken(
            userId,
            Hash(rawToken),
            DateTimeOffset.UtcNow.AddDays(7),
            ipAddress,
            institutionId);

        await _dbContext.RefreshTokens.AddAsync(entity, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return (rawToken, entity);
    }

    public async Task<Guid?> GetInstitutionIdAsync(string rawToken, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(rawToken)) return null;
        var hash = Hash(rawToken);
        return await _dbContext.RefreshTokens
            .Where(token => token.TokenHash == hash)
            .Select(token => token.InstitutionId)
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<string?> GetUserIdAsync(string rawToken, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(rawToken)) return null;
        var hash = Hash(rawToken);
        return await _dbContext.RefreshTokens
            .Where(token => token.TokenHash == hash)
            .Select(token => token.UserId)
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<(string RawToken, RefreshToken Entity)?> RotateAsync(
        string rawToken, string? ipAddress, CancellationToken cancellationToken, Guid? institutionId = null)
    {
        if (string.IsNullOrWhiteSpace(rawToken)) return null;

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable, cancellationToken);

        var now = DateTimeOffset.UtcNow;
        var hash = Hash(rawToken);
        var current = await _dbContext.RefreshTokens
            .SingleOrDefaultAsync(token => token.TokenHash == hash, cancellationToken);

        if (current is null) return null;

        if (!current.IsActive(now))
        {
            // Reuse of a rotated/revoked token is treated as compromise: revoke all sessions.
            if (current.RevokedAt is not null)
            {
                var activeTokens = await _dbContext.RefreshTokens
                    .Where(token => token.UserId == current.UserId && token.RevokedAt == null)
                    .ToListAsync(cancellationToken);
                foreach (var token in activeTokens) token.Revoke(now);
                await _dbContext.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
            }
            return null;
        }

        if (current.InstitutionId.HasValue && current.InstitutionId != institutionId)
            return null;

        var replacementRaw = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
        var replacement = new RefreshToken(
            current.UserId,
            Hash(replacementRaw),
            now.AddDays(7),
            ipAddress,
            institutionId ?? current.InstitutionId);

        current.Revoke(now, replacement.TokenHash);
        await _dbContext.RefreshTokens.AddAsync(replacement, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return (replacementRaw, replacement);
    }

    public async Task RevokeAsync(string rawToken, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(rawToken)) return;
        var token = await _dbContext.RefreshTokens
            .SingleOrDefaultAsync(item => item.TokenHash == Hash(rawToken), cancellationToken);
        if (token is null) return;
        token.Revoke(DateTimeOffset.UtcNow);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task RevokeAllAsync(string userId, CancellationToken cancellationToken)
    {
        var tokens = await _dbContext.RefreshTokens
            .Where(token => token.UserId == userId && token.RevokedAt == null)
            .ToListAsync(cancellationToken);
        var now = DateTimeOffset.UtcNow;
        foreach (var token in tokens) token.Revoke(now);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private static string Hash(string token)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
