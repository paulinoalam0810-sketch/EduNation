using Moq;
using EduNation.Application.Abstractions.Persistence;
using EduNation.Application.CourseSections;
using EduNation.Application.Exceptions;
using EduNation.Domain.Entities;

namespace EduNation.Application.Tests
{
    public class CourseSectionUseCasesTests
    {
        private readonly Mock<ICourseSectionRepository> _sectionRepository = new();
        private readonly Mock<ICourseRepository> _courseRepository = new();
        private readonly Mock<IAcademicPeriodRepository> _periodRepository = new();
        private readonly Mock<ITeacherRepository> _teacherRepository = new();
        private readonly Mock<IInstitutionSubjectRepository> _subjectRepository = new();
        private readonly Guid _subjectId = Guid.NewGuid();

        public CourseSectionUseCasesTests()
        {
            _subjectRepository.Setup(r => r.GetByIdAsync(_subjectId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new InstitutionSubject(Guid.NewGuid(), "Mathematics"));
        }

        private CreateCourseSectionUseCase CreateUseCase() =>
            new(_sectionRepository.Object, _courseRepository.Object, _periodRepository.Object, _teacherRepository.Object, _subjectRepository.Object);

        private UpdateCourseSectionUseCase UpdateUseCase() =>
            new(_sectionRepository.Object, _courseRepository.Object, _periodRepository.Object, _teacherRepository.Object, _subjectRepository.Object);

        [Fact]
        public async Task Create_ShouldPersistSection_WhenReferencesAreValid()
        {
            var course = new Course("CS-101", "Computer Science", null, 3);
            var period = new AcademicPeriod("Fall 2025", "FALL-2025", new DateOnly(2025, 9, 1), new DateOnly(2025, 12, 15));
            var teacher = new Teacher("Alam", "Paulino", "alam@example.com");

            _courseRepository.Setup(r => r.GetByIdAsync(course.Id, It.IsAny<CancellationToken>())).ReturnsAsync(course);
            _periodRepository.Setup(r => r.GetByIdAsync(period.Id, It.IsAny<CancellationToken>())).ReturnsAsync(period);
            _teacherRepository.Setup(r => r.GetByIdAsync(teacher.Id, It.IsAny<CancellationToken>())).ReturnsAsync(teacher);
            _sectionRepository.Setup(r => r.ExistsByCodeAsync("SEC-1", course.Id, period.Id, null, It.IsAny<CancellationToken>())).ReturnsAsync(false);
            _sectionRepository.Setup(r => r.AddAsync(It.IsAny<CourseSection>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((CourseSection section, CancellationToken _) => section);

            var result = await CreateUseCase().ExecuteAsync(new CourseSectionRequest
            {
                InstitutionSubjectId = _subjectId,
                CourseId = course.Id,
                AcademicPeriodId = period.Id,
                TeacherId = teacher.Id,
                Code = "sec-1",
                Name = "Morning",
                Capacity = 30
            }, CancellationToken.None);

            Assert.Equal("SEC-1", result.Code);
            _sectionRepository.Verify(r => r.AddAsync(It.IsAny<CourseSection>(), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task Create_ShouldAllowSectionWithoutAssignedTeacher()
        {
            var course = new Course("CS-102", "Mathematics", null, 3);
            var period = new AcademicPeriod("Spring 2026", "SPRING-2026", new DateOnly(2026, 1, 10), new DateOnly(2026, 6, 20));

            _courseRepository.Setup(r => r.GetByIdAsync(course.Id, It.IsAny<CancellationToken>())).ReturnsAsync(course);
            _periodRepository.Setup(r => r.GetByIdAsync(period.Id, It.IsAny<CancellationToken>())).ReturnsAsync(period);
            _sectionRepository.Setup(r => r.ExistsByCodeAsync("SEC-2", course.Id, period.Id, null, It.IsAny<CancellationToken>())).ReturnsAsync(false);
            _sectionRepository.Setup(r => r.AddAsync(It.IsAny<CourseSection>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((CourseSection section, CancellationToken _) => section);

            var result = await CreateUseCase().ExecuteAsync(new CourseSectionRequest
            {
                InstitutionSubjectId = _subjectId,
                CourseId = course.Id,
                AcademicPeriodId = period.Id,
                TeacherId = null,
                Code = "SEC-2",
                Capacity = 25
            }, CancellationToken.None);

            Assert.Null(result.TeacherId);
            _teacherRepository.Verify(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        }
        [Fact]
        public async Task Create_ShouldThrowNotFound_WhenCourseIsMissing()
        {
            var period = new AcademicPeriod("Fall 2025", "FALL-2025", new DateOnly(2025, 9, 1), new DateOnly(2025, 12, 15));
            var teacher = new Teacher("Alam", "Paulino", "alam@example.com");

            _courseRepository.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync((Course?)null);
            _periodRepository.Setup(r => r.GetByIdAsync(period.Id, It.IsAny<CancellationToken>())).ReturnsAsync(period);
            _teacherRepository.Setup(r => r.GetByIdAsync(teacher.Id, It.IsAny<CancellationToken>())).ReturnsAsync(teacher);

            await Assert.ThrowsAsync<NotFoundException>(() => CreateUseCase().ExecuteAsync(new CourseSectionRequest
            {
                CourseId = Guid.NewGuid(),
                AcademicPeriodId = period.Id,
                TeacherId = teacher.Id,
                Code = "SEC-1",
                Capacity = 30
            }, CancellationToken.None));
        }

        [Fact]
        public async Task Create_ShouldThrowConflict_WhenCodeAlreadyExists()
        {
            var course = new Course("CS-101", "Computer Science", null, 3);
            var period = new AcademicPeriod("Fall 2025", "FALL-2025", new DateOnly(2025, 9, 1), new DateOnly(2025, 12, 15));
            var teacher = new Teacher("Alam", "Paulino", "alam@example.com");

            _courseRepository.Setup(r => r.GetByIdAsync(course.Id, It.IsAny<CancellationToken>())).ReturnsAsync(course);
            _periodRepository.Setup(r => r.GetByIdAsync(period.Id, It.IsAny<CancellationToken>())).ReturnsAsync(period);
            _teacherRepository.Setup(r => r.GetByIdAsync(teacher.Id, It.IsAny<CancellationToken>())).ReturnsAsync(teacher);
            _sectionRepository.Setup(r => r.ExistsByCodeAsync("SEC-1", course.Id, period.Id, null, It.IsAny<CancellationToken>())).ReturnsAsync(true);

            await Assert.ThrowsAsync<ConflictException>(() => CreateUseCase().ExecuteAsync(new CourseSectionRequest
            {
                InstitutionSubjectId = _subjectId,
                CourseId = course.Id,
                AcademicPeriodId = period.Id,
                TeacherId = teacher.Id,
                Code = "sec-1",
                Capacity = 30
            }, CancellationToken.None));

            _sectionRepository.Verify(r => r.AddAsync(It.IsAny<CourseSection>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task GetById_ShouldThrowNotFound_WhenMissing()
        {
            _sectionRepository.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((CourseSection?)null);

            await Assert.ThrowsAsync<NotFoundException>(() => new GetCourseSectionByIdUseCase(_sectionRepository.Object)
                .ExecuteAsync(Guid.NewGuid(), CancellationToken.None));
        }

        [Fact]
        public async Task Update_ShouldAllowUnassigningTeacher()
        {
            var course = new Course("CS-103", "Science", null, 3);
            var period = new AcademicPeriod("Summer 2026", "SUMMER-2026", new DateOnly(2026, 7, 1), new DateOnly(2026, 9, 30));
            var teacher = new Teacher("Luis", "Perez", "luis-unassign@example.com");
            var section = new CourseSection(course.Id, period.Id, teacher.Id, "SEC-3", "Afternoon", 25);

            _sectionRepository.Setup(r => r.GetByIdAsync(section.Id, It.IsAny<CancellationToken>())).ReturnsAsync(section);
            _courseRepository.Setup(r => r.GetByIdAsync(course.Id, It.IsAny<CancellationToken>())).ReturnsAsync(course);
            _periodRepository.Setup(r => r.GetByIdAsync(period.Id, It.IsAny<CancellationToken>())).ReturnsAsync(period);
            _sectionRepository.Setup(r => r.ExistsByCodeAsync("SEC-3", course.Id, period.Id, section.Id, It.IsAny<CancellationToken>())).ReturnsAsync(false);
            _sectionRepository.Setup(r => r.UpdateAsync(section, It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

            var result = await UpdateUseCase().ExecuteAsync(section.Id, new CourseSectionRequest
            {
                InstitutionSubjectId = _subjectId,
                CourseId = course.Id,
                AcademicPeriodId = period.Id,
                TeacherId = null,
                Code = "SEC-3",
                Capacity = 25
            }, CancellationToken.None);

            Assert.Null(result.TeacherId);
            Assert.Null(section.TeacherId);
            _teacherRepository.Verify(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        }
        [Fact]
        public async Task Update_ShouldRejectAcademicStructureChanges_WhenSectionHasHistory()
        {
            var course = new Course("CS-110", "Science", null, 3);
            var replacementCourse = new Course("CS-111", "Advanced Science", null, 3);
            var period = new AcademicPeriod("Fall 2026", "FALL-2026", new DateOnly(2026, 9, 1), new DateOnly(2026, 12, 15));
            var section = new CourseSection(course.Id, period.Id, null, "SEC-HISTORY", "Morning", 30);
            section.AssignInstitutionSubject(_subjectId);

            _sectionRepository.Setup(r => r.GetByIdAsync(section.Id, It.IsAny<CancellationToken>())).ReturnsAsync(section);
            _courseRepository.Setup(r => r.GetByIdAsync(replacementCourse.Id, It.IsAny<CancellationToken>())).ReturnsAsync(replacementCourse);
            _periodRepository.Setup(r => r.GetByIdAsync(period.Id, It.IsAny<CancellationToken>())).ReturnsAsync(period);
            _sectionRepository.Setup(r => r.HasAcademicHistoryAsync(section.Id, It.IsAny<CancellationToken>())).ReturnsAsync(true);

            await Assert.ThrowsAsync<ConflictException>(() => UpdateUseCase().ExecuteAsync(section.Id, new CourseSectionRequest
            {
                InstitutionSubjectId = _subjectId,
                CourseId = replacementCourse.Id,
                AcademicPeriodId = period.Id,
                Code = "SEC-HISTORY",
                Capacity = 30
            }, CancellationToken.None));

            Assert.Equal(course.Id, section.CourseId);
            _sectionRepository.Verify(r => r.UpdateAsync(It.IsAny<CourseSection>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task Update_ShouldThrowConflict_WhenAnotherSectionUsesCode()
        {
            var course = new Course("CS-101", "Computer Science", null, 3);
            var period = new AcademicPeriod("Fall 2025", "FALL-2025", new DateOnly(2025, 9, 1), new DateOnly(2025, 12, 15));
            var teacher = new Teacher("Alam", "Paulino", "alam@example.com");
            var section = new CourseSection(course.Id, period.Id, teacher.Id, "SEC-1", "Morning", 30);

            _sectionRepository.Setup(r => r.GetByIdAsync(section.Id, It.IsAny<CancellationToken>())).ReturnsAsync(section);
            _courseRepository.Setup(r => r.GetByIdAsync(course.Id, It.IsAny<CancellationToken>())).ReturnsAsync(course);
            _periodRepository.Setup(r => r.GetByIdAsync(period.Id, It.IsAny<CancellationToken>())).ReturnsAsync(period);
            _teacherRepository.Setup(r => r.GetByIdAsync(teacher.Id, It.IsAny<CancellationToken>())).ReturnsAsync(teacher);
            _sectionRepository.Setup(r => r.ExistsByCodeAsync("SEC-2", course.Id, period.Id, section.Id, It.IsAny<CancellationToken>())).ReturnsAsync(true);

            await Assert.ThrowsAsync<ConflictException>(() => UpdateUseCase().ExecuteAsync(section.Id, new CourseSectionRequest
            {
                InstitutionSubjectId = _subjectId,
                CourseId = course.Id,
                AcademicPeriodId = period.Id,
                TeacherId = teacher.Id,
                Code = "sec-2",
                Capacity = 30
            }, CancellationToken.None));

            _sectionRepository.Verify(r => r.UpdateAsync(It.IsAny<CourseSection>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task Deactivate_ShouldSetInactiveAndSave()
        {
            var section = new CourseSection(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "SEC-1", "Morning", 30);
            _sectionRepository.Setup(r => r.GetByIdAsync(section.Id, It.IsAny<CancellationToken>())).ReturnsAsync(section);

            await new DeactivateCourseSectionUseCase(_sectionRepository.Object).ExecuteAsync(section.Id, CancellationToken.None);

            Assert.False(section.IsActive);
            _sectionRepository.Verify(r => r.UpdateAsync(section, It.IsAny<CancellationToken>()), Times.Once);
        }
    }
}
