using EduNation.Application.Abstractions.Persistence;
using EduNation.Application.Exceptions;
using EduNation.Domain.Entities;

namespace EduNation.Application.Grades;

public sealed class CourseSectionAcademicReportResponse
{
    public Guid CourseSectionId { get; init; }
    public int ActiveStudentCount { get; init; }
    public int StudentsWithPublishedGrades { get; init; }
    public int StudentsPendingGrades { get; init; }
    public decimal? ClassAverage { get; init; }
    public decimal? HighestResult { get; init; }
    public decimal? LowestResult { get; init; }
}

public sealed class GetCourseSectionAcademicReportUseCase
{
    private readonly ICourseSectionRepository _courseSectionRepository;
    private readonly IEnrollmentRepository _enrollmentRepository;
    private readonly IEvaluationRepository _evaluationRepository;
    private readonly IGradeRepository _gradeRepository;

    public GetCourseSectionAcademicReportUseCase(
        ICourseSectionRepository courseSectionRepository,
        IEnrollmentRepository enrollmentRepository,
        IEvaluationRepository evaluationRepository,
        IGradeRepository gradeRepository)
    {
        _courseSectionRepository = courseSectionRepository;
        _enrollmentRepository = enrollmentRepository;
        _evaluationRepository = evaluationRepository;
        _gradeRepository = gradeRepository;
    }

    public async Task<CourseSectionAcademicReportResponse> ExecuteAsync(
        Guid courseSectionId,
        CancellationToken cancellationToken)
    {
        if (courseSectionId == Guid.Empty)
            throw new ArgumentException("Course section id cannot be empty.", nameof(courseSectionId));

        var section = await _courseSectionRepository.GetByIdAsync(courseSectionId, cancellationToken);
        if (section is null)
            throw new NotFoundException("Course section not found or inactive.");

        var enrollments = (await _enrollmentRepository.GetByCourseSectionAsync(courseSectionId, cancellationToken))
            .Where(enrollment => enrollment.Status == EnrollmentStatus.Active)
            .ToArray();

        var evaluations = (await _evaluationRepository.GetByCourseSectionIdAsync(courseSectionId, cancellationToken))
            .Where(evaluation => evaluation.IsActive && evaluation.IsPublished && evaluation.MaxScore > 0 && evaluation.Weight > 0)
            .ToDictionary(evaluation => evaluation.Id);

        var grades = evaluations.Count == 0
            ? Array.Empty<Grade>()
            : (await _gradeRepository.GetByCourseSectionIdAsync(courseSectionId, cancellationToken))
                .Where(grade => evaluations.ContainsKey(grade.EvaluationId))
                .ToArray();

        var gradesByEnrollment = grades.ToLookup(grade => grade.EnrollmentId);
        var results = new List<decimal>();
        foreach (var enrollment in enrollments)
        {
            decimal weightedSum = 0;
            decimal totalWeight = 0;

            foreach (var grade in gradesByEnrollment[enrollment.Id])
            {
                var evaluation = evaluations[grade.EvaluationId];
                weightedSum += grade.Score / evaluation.MaxScore * evaluation.Weight;
                totalWeight += evaluation.Weight;
            }

            if (totalWeight > 0)
                results.Add(decimal.Round(weightedSum / totalWeight * 100, 2));
        }

        return new CourseSectionAcademicReportResponse
        {
            CourseSectionId = courseSectionId,
            ActiveStudentCount = enrollments.Length,
            StudentsWithPublishedGrades = results.Count,
            StudentsPendingGrades = enrollments.Length - results.Count,
            ClassAverage = results.Count == 0 ? null : decimal.Round(results.Average(), 2),
            HighestResult = results.Count == 0 ? null : results.Max(),
            LowestResult = results.Count == 0 ? null : results.Min()
        };
    }
}