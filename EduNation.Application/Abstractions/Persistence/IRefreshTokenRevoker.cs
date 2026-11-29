namespace EduNation.Application.Abstractions.Persistence;

public interface IRefreshTokenRevoker
{
    Task RevokeAllAsync(string userId, CancellationToken cancellationToken);
}
