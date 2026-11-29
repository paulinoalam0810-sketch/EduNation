using EduNation.Application.Abstractions.Persistence;
using EduNation.Application.Exceptions;
using EduNation.Application.Grades;
using EduNation.Domain.Entities;
using Moq;

namespace EduNation.Application.Tests;

public sealed class CourseSectionAcademicReportTests
{
    private readonly Mock<ICourseSectionRepository> _sections = new();
    private readonly Mock<IEnrollmentRepository> _enrollments = new();
    private readonly Mock<IEvaluationRepository> _evaluations = new();
    private readonly Mock<IGradeRepository> _grades = new();

    private GetCourseSectionAcademicReportUseCase CreateUseCase()
        => new(_sections.Object, _enrollments.Object, _evaluations.Object, _grades.Object);

    [Fact]
    public async Task Execute_ShouldAggregateOnlyActiveStudentsAndPublishedEvaluations()
    {
        var section = new CourseSection(Guid.NewGuid(), Guid.NewGuid(), null, "A", null, 30);
        var studentOne = new Enrollment(Guid.NewGuid(), section.Id);
        var studentTwo = new Enrollment(Guid.NewGuid(), section.Id);
        var cancelled = new Enrollment(Guid.NewGuid(), section.Id);
        cancelled.Cancel();

        var published = new Evaluation(section.Id, "Midterm", null, 100, 40, new DateOnly(2026, 1, 10));
        published.Publish();
        var draft = new Evaluation(section.Id, "Final", null, 100, 60, new DateOnly(2026, 2, 10));

        _sections.Setup(x => x.GetByIdAsync(section.Id, It.IsAny<CancellationToken>())).ReturnsAsync(section);
        _enrollments.Setup(x => x.GetByCourseSectionAsync(section.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { studentOne, studentTwo, cancelled });
        _evaluations.Setup(x => x.GetByCourseSectionIdAsync(section.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { published, draft });
        _grades.Setup(x => x.GetByCourseSectionIdAsync(section.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new Grade(published.Id, studentOne.Id, 80, null),
                new Grade(draft.Id, studentOne.Id, 100, null),
                new Grade(published.Id, cancelled.Id, 50, null)
            });

        var result = await CreateUseCase().ExecuteAsync(section.Id, CancellationToken.None);

        Assert.Equal(2, result.ActiveStudentCount);
        Assert.Equal(1, result.StudentsWithPublishedGrades);
        Assert.Equal(1, result.StudentsPendingGrades);
        Assert.Equal(80m, result.ClassAverage);
        Assert.Equal(80m, result.HighestResult);
        Assert.Equal(80m, result.LowestResult);
        _grades.Verify(x => x.GetByCourseSectionIdAsync(section.Id, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Execute_ShouldReturnNullStatistics_WhenNoPublishedGradesExist()
    {
        var section = new CourseSection(Guid.NewGuid(), Guid.NewGuid(), null, "B", null, 25);
        var enrollment = new Enrollment(Guid.NewGuid(), section.Id);

        _sections.Setup(x => x.GetByIdAsync(section.Id, It.IsAny<CancellationToken>())).ReturnsAsync(section);
        _enrollments.Setup(x => x.GetByCourseSectionAsync(section.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { enrollment });
        _evaluations.Setup(x => x.GetByCourseSectionIdAsync(section.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Evaluation>());

        var result = await CreateUseCase().ExecuteAsync(section.Id, CancellationToken.None);

        Assert.Equal(1, result.ActiveStudentCount);
        Assert.Equal(0, result.StudentsWithPublishedGrades);
        Assert.Equal(1, result.StudentsPendingGrades);
        Assert.Null(result.ClassAverage);
        Assert.Null(result.HighestResult);
        Assert.Null(result.LowestResult);
        _grades.Verify(x => x.GetByCourseSectionIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Execute_ShouldThrowNotFound_WhenSectionDoesNotExist()
    {
        _sections.Setup(x => x.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((CourseSection?)null);

        await Assert.ThrowsAsync<NotFoundException>(() => CreateUseCase().ExecuteAsync(Guid.NewGuid(), CancellationToken.None));

        _enrollments.Verify(x => x.GetByCourseSectionAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}