using EduNation.Application.Abstractions.Persistence;
using EduNation.Domain.Entities;

namespace EduNation.Application.Grades
{
    public class GetStudentSectionResultUseCase
    {
        private readonly IGradeRepository _gradeRepository;
        private readonly IEvaluationRepository _evaluationRepository;
        private readonly IEnrollmentRepository _enrollmentRepository;

        public GetStudentSectionResultUseCase(
            IGradeRepository gradeRepository,
            IEvaluationRepository evaluationRepository,
            IEnrollmentRepository enrollmentRepository)
        {
            _gradeRepository = gradeRepository;
            _evaluationRepository = evaluationRepository;
            _enrollmentRepository = enrollmentRepository;
        }

        public async Task<StudentSectionResultResponse> ExecuteAsync(
            Guid studentId,
            Guid courseSectionId,
            CancellationToken cancellationToken)
        {
            if (studentId == Guid.Empty)
                throw new ArgumentException("Student id cannot be empty.", nameof(studentId));

            if (courseSectionId == Guid.Empty)
                throw new ArgumentException("Course section id cannot be empty.", nameof(courseSectionId));

            var enrollments = await _enrollmentRepository.GetByStudentAsync(studentId, cancellationToken);
            var enrollmentIds = enrollments
                .Where(enrollment => enrollment.CourseSectionId == courseSectionId
                    && enrollment.Status == EnrollmentStatus.Active)
                .Select(enrollment => enrollment.Id)
                .ToHashSet();

            if (enrollmentIds.Count == 0)
                return CreateResponse(studentId, courseSectionId, null, 0, 0, []);

            var evaluations = await _evaluationRepository.GetByCourseSectionIdAsync(courseSectionId, cancellationToken);
            var publishedEvaluations = evaluations
                .Where(evaluation => evaluation.IsActive && evaluation.IsPublished && evaluation.MaxScore > 0)
                .OrderBy(evaluation => evaluation.EvaluationDate)
                .ThenBy(evaluation => evaluation.Name)
                .ToList();

            if (publishedEvaluations.Count == 0)
                return CreateResponse(studentId, courseSectionId, null, 0, 0, []);

            var grades = await _gradeRepository.GetByStudentIdAsync(studentId, cancellationToken);
            var gradesByEvaluation = grades
                .Where(grade => enrollmentIds.Contains(grade.EnrollmentId))
                .GroupBy(grade => grade.EvaluationId)
                .ToDictionary(group => group.Key, group => group.OrderByDescending(grade => grade.UpdatedAt).First());

            var evaluationResults = publishedEvaluations.Select(evaluation =>
            {
                gradesByEvaluation.TryGetValue(evaluation.Id, out var grade);
                return new StudentEvaluationResultResponse
                {
                    EvaluationId = evaluation.Id,
                    Name = evaluation.Name,
                    Description = evaluation.Description,
                    EvaluationDate = evaluation.EvaluationDate,
                    MaxScore = evaluation.MaxScore,
                    Weight = evaluation.Weight,
                    Score = grade?.Score,
                    Percentage = grade is null ? null : grade.Score / evaluation.MaxScore * 100,
                    Comments = grade?.Comments
                };
            }).ToList();

            decimal weightedSum = 0;
            decimal totalWeight = 0;
            var gradesCount = 0;

            foreach (var result in evaluationResults.Where(item => item.Score.HasValue))
            {
                weightedSum += result.Score!.Value / result.MaxScore * result.Weight;
                totalWeight += result.Weight;
                gradesCount++;
            }

            return CreateResponse(
                studentId,
                courseSectionId,
                totalWeight > 0 ? weightedSum / totalWeight * 100 : null,
                totalWeight,
                gradesCount,
                evaluationResults);
        }

        private static StudentSectionResultResponse CreateResponse(
            Guid studentId,
            Guid courseSectionId,
            decimal? weightedScore,
            decimal totalWeight,
            int gradesCount,
            IReadOnlyList<StudentEvaluationResultResponse> evaluations)
        {
            return new StudentSectionResultResponse
            {
                StudentId = studentId,
                CourseSectionId = courseSectionId,
                WeightedScore = weightedScore,
                TotalWeight = totalWeight,
                GradesCount = gradesCount,
                Evaluations = evaluations
            };
        }
    }
}
