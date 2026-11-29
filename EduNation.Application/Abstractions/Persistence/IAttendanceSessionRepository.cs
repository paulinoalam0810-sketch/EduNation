using EduNation.Domain.Entities;
namespace EduNation.Application.Abstractions.Persistence;
public interface IAttendanceSessionRepository
{
    Task<AttendanceSession> AddAsync(AttendanceSession session,CancellationToken cancellationToken);
    Task<AttendanceSession?> GetByIdAsync(Guid id,CancellationToken cancellationToken);
    Task<IReadOnlyList<AttendanceSession>> GetBySectionAndDateAsync(Guid sectionId,DateOnly date,CancellationToken cancellationToken);
}
