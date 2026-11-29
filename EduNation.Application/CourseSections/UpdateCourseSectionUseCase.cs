using EduNation.Application.Abstractions.Persistence;
using EduNation.Application.Exceptions;

namespace EduNation.Application.CourseSections
{
    public class UpdateCourseSectionUseCase
    {
        private readonly ICourseSectionRepository _courseSectionRepository;
        private readonly ICourseRepository _courseRepository;
        private readonly IAcademicPeriodRepository _academicPeriodRepository;
        private readonly ITeacherRepository _teacherRepository;
        private readonly IInstitutionSubjectRepository? _institutionSubjectRepository;

        public UpdateCourseSectionUseCase(
            ICourseSectionRepository courseSectionRepository,
            ICourseRepository courseRepository,
            IAcademicPeriodRepository academicPeriodRepository,
            ITeacherRepository teacherRepository, IInstitutionSubjectRepository? institutionSubjectRepository = null)
        {
            _courseSectionRepository = courseSectionRepository;
            _courseRepository = courseRepository;
            _academicPeriodRepository = academicPeriodRepository;
            _teacherRepository = teacherRepository;
            _institutionSubjectRepository = institutionSubjectRepository;
        }

        public async Task<CourseSectionResponse> ExecuteAsync(Guid id, CourseSectionRequest request, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(request);

            var courseSection = await _courseSectionRepository.GetByIdAsync(id, cancellationToken);
            if (courseSection is null)
                throw new NotFoundException("Course section not found.");

            var course = await _courseRepository.GetByIdAsync(request.CourseId, cancellationToken);
            if (course is null)
                throw new NotFoundException("Course not found or inactive.");

            var academicPeriod = await _academicPeriodRepository.GetByIdAsync(request.AcademicPeriodId, cancellationToken);
            if (academicPeriod is null)
                throw new NotFoundException("Academic period not found or inactive.");

            if (request.TeacherId.HasValue)
            {
                var teacher = await _teacherRepository.GetByIdAsync(request.TeacherId.Value, cancellationToken);
                if (teacher is null)
                    throw new NotFoundException("Teacher not found or inactive.");
            }

            if (request.InstitutionSubjectId == Guid.Empty)
                throw new ArgumentException("An institution subject is required for every course section.", nameof(request.InstitutionSubjectId));

            if (_institutionSubjectRepository is null)
                throw new InvalidOperationException("Institution subject repository is not configured.");

            var subject = await _institutionSubjectRepository.GetByIdAsync(request.InstitutionSubjectId, cancellationToken);
            if (subject is null)
                throw new NotFoundException("Institution subject not found or disabled.");

            var academicStructureChanged = courseSection.CourseId != request.CourseId
                || courseSection.AcademicPeriodId != request.AcademicPeriodId
                || courseSection.InstitutionSubjectId != request.InstitutionSubjectId;
            if (academicStructureChanged
                && await _courseSectionRepository.HasAcademicHistoryAsync(id, cancellationToken))
            {
                throw new ConflictException(
                    "A course section with enrollments, evaluations, or attendance history cannot change its course, academic period, or subject.");
            }

            courseSection.AssignInstitutionSubject(request.InstitutionSubjectId);
var activeEnrollmentCount = await _courseSectionRepository.GetActiveEnrollmentCountAsync(id, cancellationToken);
            if (request.Capacity < activeEnrollmentCount)
                throw new ConflictException($"Capacity cannot be lower than the {activeEnrollmentCount} active enrollments already assigned to this section.");

            courseSection.Update(request.CourseId, request.AcademicPeriodId, request.TeacherId, request.Code, request.Name, request.Capacity);

            if (await _courseSectionRepository.ExistsByCodeAsync(courseSection.Code, courseSection.CourseId, courseSection.AcademicPeriodId, id, cancellationToken))
                throw new ConflictException("A course section with this code already exists for the course and period.");

            await _courseSectionRepository.UpdateAsync(courseSection, cancellationToken);
            return CreateCourseSectionUseCase.ToResponse(courseSection);
        }
    }
}
