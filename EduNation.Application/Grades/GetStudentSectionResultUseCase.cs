using EduNation.Application.Abstractions.Persistence;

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
                .Where(enrollment => enrollment.CourseSectionId == courseSectionId)
                .Select(enrollment => enrollment.Id)
                .ToHashSet();

            if (enrollmentIds.Count == 0)
            {
                return CreateResponse(studentId, courseSectionId, null, 0);
            }

            var evaluations = await _evaluationRepository.GetByCourseSectionIdAsync(courseSectionId, cancellationToken);
            var publishedEvaluations = evaluations
                .Where(evaluation => evaluation.IsActive && evaluation.IsPublished && evaluation.MaxScore > 0)
                .ToDictionary(evaluation => evaluation.Id);

            if (publishedEvaluations.Count == 0)
            {
                return CreateResponse(studentId, courseSectionId, null, 0);
            }

            var grades = await _gradeRepository.GetByStudentIdAsync(studentId, cancellationToken);
            decimal weightedSum = 0;
            decimal totalWeight = 0;
            var gradesCount = 0;

            foreach (var grade in grades)
            {
                if (!enrollmentIds.Contains(grade.EnrollmentId)
                    || !publishedEvaluations.TryGetValue(grade.EvaluationId, out var evaluation))
                {
                    continue;
                }

                weightedSum += grade.Score / evaluation.MaxScore * evaluation.Weight;
                totalWeight += evaluation.Weight;
                gradesCount++;
            }

            return CreateResponse(studentId, courseSectionId, totalWeight > 0 ? weightedSum / totalWeight * 100 : null, totalWeight, gradesCount);
        }

        private static StudentSectionResultResponse CreateResponse(
            Guid studentId,
            Guid courseSectionId,
            decimal? weightedScore,
            decimal totalWeight,
            int gradesCount = 0)
        {
            return new StudentSectionResultResponse
            {
                StudentId = studentId,
                CourseSectionId = courseSectionId,
                WeightedScore = weightedScore,
                TotalWeight = totalWeight,
                GradesCount = gradesCount
            };
        }
    }
}