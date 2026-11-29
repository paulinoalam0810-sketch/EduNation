using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using EduNation.Application.Abstractions.Persistence;
using EduNation.Application.Exceptions;
using EduNation.Domain.Entities;
using EduNation.Infrastructure.Persistence;

namespace EduNation.Infrastructure.Persistence.Repositories
{
    public class AcademicPeriodRepository : IAcademicPeriodRepository
    {
        private readonly ApplicationDbContext _applicationDbContext;

        public AcademicPeriodRepository(ApplicationDbContext applicationDbContext)
        {
            _applicationDbContext = applicationDbContext;
        }

        public async Task<AcademicPeriod> AddAsync(AcademicPeriod academicPeriod, CancellationToken cancellationToken)
        {
            await using var transaction = await _applicationDbContext.Database.BeginTransactionAsync(
                System.Data.IsolationLevel.Serializable, cancellationToken);
            try
            {
                var overlaps = await _applicationDbContext.AcademicPeriods.AnyAsync(period =>
                    period.IsActive
                    && academicPeriod.StartDate <= period.EndDate
                    && academicPeriod.EndDate >= period.StartDate,
                    cancellationToken);
                if (overlaps)
                    throw new ConflictException("Academic periods cannot overlap within the same institution.");

                await _applicationDbContext.AcademicPeriods.AddAsync(academicPeriod, cancellationToken);
                await _applicationDbContext.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return academicPeriod;
            }
            catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
            {
                await transaction.RollbackAsync(cancellationToken);
                throw new ConflictException("An academic period with this code already exists.");
            }
            catch
            {
                await transaction.RollbackAsync(cancellationToken);
                throw;
            }
        }

        public Task<AcademicPeriod?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
        {
            return _applicationDbContext.AcademicPeriods
                .FirstOrDefaultAsync(academicPeriod => academicPeriod.Id == id && academicPeriod.IsActive, cancellationToken);
        }

        public async Task<IReadOnlyList<AcademicPeriod>> GetAllAsync(CancellationToken cancellationToken)
        {
            return await _applicationDbContext.AcademicPeriods
                .AsNoTracking()
                .Where(academicPeriod => academicPeriod.IsActive)
                .OrderBy(academicPeriod => academicPeriod.Code)
                .ThenBy(academicPeriod => academicPeriod.Id)
                .ToListAsync(cancellationToken);
        }

        public Task<bool> ExistsByCodeAsync(string code, Guid? excludedId, CancellationToken cancellationToken)
        {
            return _applicationDbContext.AcademicPeriods.AnyAsync(
                academicPeriod => academicPeriod.Code == code && (!excludedId.HasValue || academicPeriod.Id != excludedId.Value),
                cancellationToken);
        }

        public Task<bool> HasOverlapAsync(DateOnly startDate, DateOnly endDate, Guid? excludedId, CancellationToken cancellationToken)
        {
            return _applicationDbContext.AcademicPeriods.AnyAsync(period =>
                period.IsActive
                && (!excludedId.HasValue || period.Id != excludedId.Value)
                && startDate <= period.EndDate
                && endDate >= period.StartDate,
                cancellationToken);
        }
        public Task<bool> HasAttendanceSessionsOutsideRangeAsync(Guid academicPeriodId, DateOnly startDate, DateOnly endDate, CancellationToken cancellationToken)
        {
            return (
                from session in _applicationDbContext.AttendanceSessions
                join section in _applicationDbContext.CourseSections on session.CourseSectionId equals section.Id
                where section.AcademicPeriodId == academicPeriodId
                    && (session.SessionDate < startDate || session.SessionDate > endDate)
                select session.Id
            ).AnyAsync(cancellationToken);
        }

        public async Task UpdateAsync(AcademicPeriod academicPeriod, CancellationToken cancellationToken)
        {
            await using var transaction = await _applicationDbContext.Database.BeginTransactionAsync(
                System.Data.IsolationLevel.Serializable, cancellationToken);
            try
            {
                var overlaps = await _applicationDbContext.AcademicPeriods.AnyAsync(period =>
                    period.IsActive
                    && period.Id != academicPeriod.Id
                    && academicPeriod.StartDate <= period.EndDate
                    && academicPeriod.EndDate >= period.StartDate,
                    cancellationToken);
                if (overlaps)
                    throw new ConflictException("Academic periods cannot overlap within the same institution.");

                await _applicationDbContext.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
            }
            catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
            {
                await transaction.RollbackAsync(cancellationToken);
                throw new ConflictException("An academic period with this code already exists.");
            }
            catch
            {
                await transaction.RollbackAsync(cancellationToken);
                throw;
            }
        }

        private static bool IsUniqueConstraintViolation(Exception exception)
        {
            var providerException = exception.GetBaseException();
            if (providerException is SqlException sqlException)
                return sqlException.Number is 2601 or 2627;

            if (providerException.GetType().FullName != "Microsoft.Data.Sqlite.SqliteException")
                return false;

            var exceptionType = providerException.GetType();
            var errorCode = exceptionType.GetProperty("SqliteErrorCode")?.GetValue(providerException);
            var extendedErrorCode = exceptionType.GetProperty("SqliteExtendedErrorCode")?.GetValue(providerException);
            return errorCode is int code && code == 19
                && extendedErrorCode is int extended && extended is 1555 or 2067;
        }
    }
}
