using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using EduNation.Application.Abstractions.Persistence;
using EduNation.Application.Exceptions;
using EduNation.Domain.Entities;
using EduNation.Infrastructure.Persistence;

namespace EduNation.Infrastructure.Persistence.Repositories
{
    public class CourseSectionRepository : ICourseSectionRepository
    {
        private readonly ApplicationDbContext _applicationDbContext;

        public CourseSectionRepository(ApplicationDbContext applicationDbContext)
        {
            _applicationDbContext = applicationDbContext;
        }

        public async Task<CourseSection> AddAsync(CourseSection courseSection, CancellationToken cancellationToken)
        {
            await _applicationDbContext.CourseSections.AddAsync(courseSection, cancellationToken);
            try
            {
                await _applicationDbContext.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
            {
                throw new ConflictException("A course section with this code already exists for the course and period.");
            }

            return courseSection;
        }

        public Task<CourseSection?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
        {
            return _applicationDbContext.CourseSections
                .FirstOrDefaultAsync(courseSection => courseSection.Id == id && courseSection.IsActive, cancellationToken);
        }

        public async Task<IReadOnlyList<CourseSection>> GetAllAsync(CancellationToken cancellationToken)
        {
            return await _applicationDbContext.CourseSections
                .AsNoTracking()
                .Where(courseSection => courseSection.IsActive)
                .OrderBy(courseSection => courseSection.Code)
                .ThenBy(courseSection => courseSection.Id)
                .ToListAsync(cancellationToken);
        }

        public async Task<IReadOnlyList<CourseSection>> GetByCourseIdAsync(Guid courseId, CancellationToken cancellationToken)
        {
            return await _applicationDbContext.CourseSections
                .AsNoTracking()
                .Where(courseSection => courseSection.CourseId == courseId && courseSection.IsActive)
                .OrderBy(courseSection => courseSection.Code)
                .ThenBy(courseSection => courseSection.Id)
                .ToListAsync(cancellationToken);
        }

        public async Task<IReadOnlyList<CourseSection>> GetByAcademicPeriodIdAsync(Guid academicPeriodId, CancellationToken cancellationToken)
        {
            return await _applicationDbContext.CourseSections
                .AsNoTracking()
                .Where(courseSection => courseSection.AcademicPeriodId == academicPeriodId && courseSection.IsActive)
                .OrderBy(courseSection => courseSection.Code)
                .ThenBy(courseSection => courseSection.Id)
                .ToListAsync(cancellationToken);
        }

        public async Task<IReadOnlyList<CourseSection>> GetByTeacherIdAsync(Guid teacherId, CancellationToken cancellationToken)
        {
            return await _applicationDbContext.CourseSections
                .AsNoTracking()
                .Where(courseSection => courseSection.TeacherId == teacherId && courseSection.IsActive)
                .OrderBy(courseSection => courseSection.Code)
                .ThenBy(courseSection => courseSection.Id)
                .ToListAsync(cancellationToken);
        }

        public Task<bool> ExistsByCodeAsync(string code, Guid courseId, Guid academicPeriodId, Guid? excludedId, CancellationToken cancellationToken)
        {
            return _applicationDbContext.CourseSections.AnyAsync(
                courseSection => courseSection.Code == code
                    && courseSection.CourseId == courseId
                    && courseSection.AcademicPeriodId == academicPeriodId
                    && (!excludedId.HasValue || courseSection.Id != excludedId.Value),
                cancellationToken);
        }

        public Task<int> GetActiveEnrollmentCountAsync(Guid courseSectionId, CancellationToken cancellationToken)
            => _applicationDbContext.Enrollments.CountAsync(enrollment => enrollment.CourseSectionId == courseSectionId && enrollment.Status == EnrollmentStatus.Active, cancellationToken);

        public async Task<bool> HasAcademicHistoryAsync(Guid courseSectionId, CancellationToken cancellationToken)
        {
            return await _applicationDbContext.Enrollments.AnyAsync(item => item.CourseSectionId == courseSectionId, cancellationToken)
                || await _applicationDbContext.Evaluations.AnyAsync(item => item.CourseSectionId == courseSectionId, cancellationToken)
                || await _applicationDbContext.AttendanceSessions.AnyAsync(item => item.CourseSectionId == courseSectionId, cancellationToken);
        }

        public async Task UpdateAsync(CourseSection courseSection, CancellationToken cancellationToken)
        {
            await using var transaction = await _applicationDbContext.Database.BeginTransactionAsync(
                System.Data.IsolationLevel.Serializable, cancellationToken);
            try
            {
                _applicationDbContext.ChangeTracker.DetectChanges();
                var sectionEntry = _applicationDbContext.Entry(courseSection);
                var academicStructureChanged = sectionEntry.Property(item => item.CourseId).IsModified
                    || sectionEntry.Property(item => item.AcademicPeriodId).IsModified
                    || sectionEntry.Property(item => item.InstitutionSubjectId).IsModified;
                if (academicStructureChanged && await HasAcademicHistoryAsync(courseSection.Id, cancellationToken))
                {
                    throw new ConflictException(
                        "A course section with enrollments, evaluations, or attendance history cannot change its course, academic period, or subject.");
                }

                var activeEnrollmentCount = await _applicationDbContext.Enrollments.CountAsync(
                    enrollment => enrollment.CourseSectionId == courseSection.Id
                        && enrollment.Status == EnrollmentStatus.Active,
                    cancellationToken);

                if (courseSection.Capacity < activeEnrollmentCount)
                    throw new ConflictException($"Capacity cannot be lower than the {activeEnrollmentCount} active enrollments already assigned to this section.");

                await _applicationDbContext.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
            }
            catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
            {
                await transaction.RollbackAsync(cancellationToken);
                throw new ConflictException("A course section with this code already exists for the course and period.");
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
