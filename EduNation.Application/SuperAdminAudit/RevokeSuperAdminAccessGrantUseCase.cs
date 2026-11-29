using EduNation.Application.Abstractions.Persistence;

namespace EduNation.Application.SuperAdminAudit;

public sealed class RevokeSuperAdminAccessGrantUseCase
{
    private readonly ISuperAdminAuditRepository _repository;

    public RevokeSuperAdminAccessGrantUseCase(ISuperAdminAuditRepository repository) => _repository = repository;

    public Task<bool> ExecuteAsync(
        Guid grantId,
        string actorUserId,
        string reason,
        CancellationToken cancellationToken)
    {
        if (grantId == Guid.Empty)
            throw new ArgumentException("Grant id cannot be empty.", nameof(grantId));
        if (string.IsNullOrWhiteSpace(actorUserId))
            throw new ArgumentException("Actor user id is required.", nameof(actorUserId));
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length < 10 || reason.Trim().Length > 500)
            throw new ArgumentException("A reason of 10 to 500 characters is required.", nameof(reason));

        return _repository.RevokeAccessGrantAsync(grantId, actorUserId, reason.Trim(), cancellationToken);
    }
}
