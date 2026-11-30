using EduNation.Application.Notifications;

namespace EduNation.Application.Abstractions.Persistence;

public interface IInstitutionNotificationService
{
    Task<IReadOnlyList<InstitutionNotificationItem>> GetMineAsync(
        int take, bool unreadOnly, CancellationToken cancellationToken);

    Task<int> GetUnreadCountAsync(CancellationToken cancellationToken);
    Task<bool> MarkReadAsync(Guid notificationId, CancellationToken cancellationToken);
    Task<int> MarkAllReadAsync(CancellationToken cancellationToken);

    Task<int> NotifyEvaluationPublishedAsync(Guid evaluationId, CancellationToken cancellationToken);
    Task<int> NotifyAttendanceRecordedAsync(Guid attendanceId, CancellationToken cancellationToken);
    Task<int> NotifyChargeCreatedAsync(Guid chargeId, CancellationToken cancellationToken);
    Task<int> NotifyPaymentRecordedAsync(Guid paymentId, CancellationToken cancellationToken);
}
