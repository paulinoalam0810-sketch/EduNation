using EduNation.Application.SuperAdminAudit;

namespace EduNation.Application.Abstractions.Persistence;

public interface ISuperAdminAuditRepository
{
    Task<SuperAdminAuditPage> GetPageAsync(int page, int pageSize, CancellationToken cancellationToken);
    Task<IReadOnlyList<SuperAdminAccessGrantItem>> GetAccessGrantsAsync(CancellationToken cancellationToken);
    Task<bool> RevokeAccessGrantAsync(Guid grantId, string actorUserId, string reason, CancellationToken cancellationToken);
}
