using EduNation.Application.Abstractions.Persistence;
using EduNation.Application.InstitutionReports;
using EduNation.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EduNation.Infrastructure.Persistence.Repositories;

public sealed class InstitutionAcademicReportRepository : IInstitutionAcademicReportRepository
{
    private readonly ApplicationDbContext _db;

    public InstitutionAcademicReportRepository(ApplicationDbContext db) => _db = db;

    public async Task<AcademicPeriodAcademicOverview?> GetAcademicOverviewAsync(
        Guid academicPeriodId,
        CancellationToken cancellationToken)
    {
        var periodExists = await _db.AcademicPeriods.AsNoTracking()
            .AnyAsync(item => item.Id == academicPeriodId, cancellationToken);
        if (!periodExists)
            return null;

        var sectionIds = await _db.CourseSections.AsNoTracking()
            .Where(item => item.AcademicPeriodId == academicPeriodId && item.IsActive)
            .Select(item => item.Id)
            .ToListAsync(cancellationToken);

        var enrollments = await _db.Enrollments.AsNoTracking()
            .Where(item => sectionIds.Contains(item.CourseSectionId) && item.Status == EnrollmentStatus.Active)
            .Select(item => new EnrollmentRow(item.Id, item.StudentId))
            .ToListAsync(cancellationToken);

        var evaluations = await _db.Evaluations.AsNoTracking()
            .Where(item => sectionIds.Contains(item.CourseSectionId)
                && item.IsActive && item.IsPublished && item.MaxScore > 0 && item.Weight > 0)
            .Select(item => new EvaluationRow(item.Id, item.MaxScore, item.Weight))
            .ToListAsync(cancellationToken);

        var evaluationMap = evaluations.ToDictionary(item => item.Id);
        var enrollmentIds = enrollments.Select(item => item.Id).ToList();
        var evaluationIds = evaluations.Select(item => item.Id).ToList();
        var grades = await _db.Grades.AsNoTracking()
            .Where(item => enrollmentIds.Contains(item.EnrollmentId)
                && evaluationIds.Contains(item.EvaluationId))
            .Select(item => new GradeRow(item.EnrollmentId, item.EvaluationId, item.Score))
            .ToListAsync(cancellationToken);

        var gradesByEnrollment = grades.ToLookup(item => item.EnrollmentId);
        var results = new List<decimal>();

        foreach (var enrollment in enrollments)
        {
            decimal weightedTotal = 0;
            decimal weightTotal = 0;

            foreach (var grade in gradesByEnrollment[enrollment.Id])
            {
                var evaluation = evaluationMap[grade.EvaluationId];
                weightedTotal += grade.Score / evaluation.MaxScore * evaluation.Weight;
                weightTotal += evaluation.Weight;
            }

            if (weightTotal > 0)
                results.Add(decimal.Round(weightedTotal / weightTotal * 100, 2));
        }

        return new AcademicPeriodAcademicOverview(
            academicPeriodId,
            sectionIds.Count,
            enrollments.Count,
            enrollments.Select(item => item.StudentId).Distinct().Count(),
            results.Count,
            enrollments.Count - results.Count,
            results.Count == 0 ? null : decimal.Round(results.Average(), 2),
            results.Count == 0 ? null : results.Max(),
            results.Count == 0 ? null : results.Min());
    }

    public async Task<AcademicPeriodAttendanceOverview?> GetAttendanceOverviewAsync(
        Guid academicPeriodId,
        CancellationToken cancellationToken)
    {
        var periodExists = await _db.AcademicPeriods.AsNoTracking()
            .AnyAsync(item => item.Id == academicPeriodId, cancellationToken);
        if (!periodExists)
            return null;

        var sectionIds = await _db.CourseSections.AsNoTracking()
            .Where(item => item.AcademicPeriodId == academicPeriodId && item.IsActive)
            .Select(item => item.Id)
            .ToListAsync(cancellationToken);

        var enrollmentIds = await _db.Enrollments.AsNoTracking()
            .Where(item => sectionIds.Contains(item.CourseSectionId) && item.Status == EnrollmentStatus.Active)
            .Select(item => item.Id)
            .ToListAsync(cancellationToken);

        var statuses = await _db.Attendances.AsNoTracking()
            .Where(item => enrollmentIds.Contains(item.EnrollmentId))
            .Select(item => item.Status)
            .ToListAsync(cancellationToken);

        var present = statuses.Count(item => item == AttendanceStatus.Present);
        var absent = statuses.Count(item => item == AttendanceStatus.Absent);
        var late = statuses.Count(item => item == AttendanceStatus.Late);
        var excused = statuses.Count(item => item == AttendanceStatus.Excused);
        var denominator = present + absent + late;

        return new AcademicPeriodAttendanceOverview(
            academicPeriodId,
            sectionIds.Count,
            enrollmentIds.Count,
            statuses.Count,
            present,
            absent,
            late,
            excused,
            denominator == 0 ? null : decimal.Round((decimal)(present + late) / denominator * 100, 2));
    }

    private sealed record EnrollmentRow(Guid Id, Guid StudentId);
    private sealed record EvaluationRow(Guid Id, decimal MaxScore, decimal Weight);
    private sealed record GradeRow(Guid EnrollmentId, Guid EvaluationId, decimal Score);
}
