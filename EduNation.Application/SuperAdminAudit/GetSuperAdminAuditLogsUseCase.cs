using EduNation.Application.Abstractions.Persistence;

namespace EduNation.Application.SuperAdminAudit;

public sealed class GetSuperAdminAuditLogsUseCase
{
    private readonly ISuperAdminAuditRepository _repository;

    public GetSuperAdminAuditLogsUseCase(ISuperAdminAuditRepository repository) => _repository = repository;

    public Task<SuperAdminAuditPage> ExecuteAsync(int page, int pageSize, CancellationToken cancellationToken)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        return _repository.GetPageAsync(page, pageSize, cancellationToken);
    }

    public Task<IReadOnlyList<SuperAdminAccessGrantItem>> GetAccessGrantsAsync(CancellationToken cancellationToken)
        => _repository.GetAccessGrantsAsync(cancellationToken);
}
