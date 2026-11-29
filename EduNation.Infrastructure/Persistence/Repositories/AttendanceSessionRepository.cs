using Microsoft.EntityFrameworkCore;
using EduNation.Application.Abstractions.Persistence;
using EduNation.Domain.Entities;
namespace EduNation.Infrastructure.Persistence.Repositories;
public sealed class AttendanceSessionRepository : IAttendanceSessionRepository
{
    private readonly ApplicationDbContext _context;
    public AttendanceSessionRepository(ApplicationDbContext context)=>_context=context;
    public async Task<AttendanceSession> AddAsync(AttendanceSession session,CancellationToken cancellationToken)
    { await _context.AttendanceSessions.AddAsync(session,cancellationToken); await _context.SaveChangesAsync(cancellationToken); return session; }
    public Task<AttendanceSession?> GetByIdAsync(Guid id,CancellationToken cancellationToken)
        => _context.AttendanceSessions.AsNoTracking().FirstOrDefaultAsync(x=>x.Id==id,cancellationToken);
    public async Task<IReadOnlyList<AttendanceSession>> GetBySectionAndDateAsync(Guid sectionId,DateOnly date,CancellationToken cancellationToken)
        => await _context.AttendanceSessions.AsNoTracking().Where(x=>x.CourseSectionId==sectionId && x.SessionDate==date).OrderBy(x=>x.StartTime).ToListAsync(cancellationToken);
}
