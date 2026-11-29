using Moq;
using EduNation.Application.Abstractions.Persistence;
using EduNation.Application.Attendances;
using EduNation.Application.Exceptions;
using EduNation.Domain.Entities;

namespace EduNation.Application.Tests
{
    public class AttendanceUseCasesTests
    {
        private readonly Mock<IAttendanceRepository> _attendanceRepository = new();
        private readonly Mock<IEnrollmentRepository> _enrollmentRepository = new();
        private readonly Mock<IAttendanceSessionRepository> _attendanceSessionRepository = new();
        private readonly Mock<ICourseSectionRepository> _courseSectionRepository = new();
        private readonly Mock<IAcademicPeriodRepository> _academicPeriodRepository = new();


        [Fact]
        public async Task Create_ShouldPersistAttendance_WhenEnrollmentIsActive()
        {
            var enrollment = new Enrollment(Guid.NewGuid(), Guid.NewGuid());
            _enrollmentRepository.Setup(r => r.GetByIdAsync(enrollment.Id, It.IsAny<CancellationToken>())).ReturnsAsync(enrollment);
            _attendanceRepository.Setup(r => r.AddAsync(It.IsAny<Attendance>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((Attendance attendance, CancellationToken _) => attendance);

            var result = await new CreateAttendanceUseCase(_attendanceRepository.Object, _enrollmentRepository.Object, _attendanceSessionRepository.Object).ExecuteAsync(
                new AttendanceRequest { EnrollmentId = enrollment.Id, Date = new DateOnly(2025, 9, 1), Status = AttendanceStatus.Present },
                CancellationToken.None);

            Assert.Equal(enrollment.Id, result.EnrollmentId);
            Assert.Equal(AttendanceStatus.Present, result.Status);
            _attendanceRepository.Verify(r => r.AddAsync(It.IsAny<Attendance>(), It.IsAny<CancellationToken>()), Times.Once);
        }


        [Fact]
        public async Task Create_ShouldThrowNotFound_WhenEnrollmentIsMissing()
        {
            _enrollmentRepository.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((Enrollment?)null);

            await Assert.ThrowsAsync<NotFoundException>(() => new CreateAttendanceUseCase(_attendanceRepository.Object, _enrollmentRepository.Object, _attendanceSessionRepository.Object).ExecuteAsync(
                new AttendanceRequest { EnrollmentId = Guid.NewGuid(), Date = new DateOnly(2025, 9, 1), Status = AttendanceStatus.Present },
                CancellationToken.None));
        }


        [Fact]
        public async Task Create_ShouldThrowNotFound_WhenEnrollmentIsCancelled()
        {
            var enrollment = new Enrollment(Guid.NewGuid(), Guid.NewGuid());
            enrollment.Cancel();
            _enrollmentRepository.Setup(r => r.GetByIdAsync(enrollment.Id, It.IsAny<CancellationToken>())).ReturnsAsync(enrollment);

            await Assert.ThrowsAsync<NotFoundException>(() => new CreateAttendanceUseCase(_attendanceRepository.Object, _enrollmentRepository.Object, _attendanceSessionRepository.Object).ExecuteAsync(
                new AttendanceRequest { EnrollmentId = enrollment.Id, Date = new DateOnly(2025, 9, 1), Status = AttendanceStatus.Present },
                CancellationToken.None));
        }


        [Fact]
        public async Task Create_ShouldPropagateConflict_WhenDuplicateExists()
        {
            var enrollment = new Enrollment(Guid.NewGuid(), Guid.NewGuid());
            _enrollmentRepository.Setup(r => r.GetByIdAsync(enrollment.Id, It.IsAny<CancellationToken>())).ReturnsAsync(enrollment);
            _attendanceRepository.Setup(r => r.AddAsync(It.IsAny<Attendance>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new ConflictException("An attendance record for this enrollment and date already exists."));

            await Assert.ThrowsAsync<ConflictException>(() => new CreateAttendanceUseCase(_attendanceRepository.Object, _enrollmentRepository.Object, _attendanceSessionRepository.Object).ExecuteAsync(
                new AttendanceRequest { EnrollmentId = enrollment.Id, Date = new DateOnly(2025, 9, 1), Status = AttendanceStatus.Present },
                CancellationToken.None));
        }                        [Fact]
        public async Task Create_ShouldPersistAttendance_WhenSessionMatchesEnrollmentAndDate()
        {
            var sectionId = Guid.NewGuid();
            var enrollment = new Enrollment(Guid.NewGuid(), sectionId);
            var date = new DateOnly(2025, 9, 1);
            var session = new AttendanceSession(sectionId, date, new TimeOnly(8, 0));

            _enrollmentRepository.Setup(r => r.GetByIdAsync(enrollment.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(enrollment);
            _attendanceSessionRepository.Setup(r => r.GetByIdAsync(session.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(session);
            _attendanceRepository.Setup(r => r.AddAsync(It.IsAny<Attendance>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((Attendance attendance, CancellationToken _) => attendance);

            var result = await new CreateAttendanceUseCase(
                _attendanceRepository.Object,
                _enrollmentRepository.Object,
                _attendanceSessionRepository.Object).ExecuteAsync(
                    new AttendanceRequest
                    {
                        EnrollmentId = enrollment.Id,
                        AttendanceSessionId = session.Id,
                        Date = date,
                        Status = AttendanceStatus.Present
                    },
                    CancellationToken.None);

            Assert.Equal(session.Id, result.AttendanceSessionId);
            _attendanceRepository.Verify(
                r => r.AddAsync(It.IsAny<Attendance>(), It.IsAny<CancellationToken>()),
                Times.Once);
        }


        [Fact]
        public async Task Create_ShouldThrowNotFound_WhenAttendanceSessionIsMissing()
        {
            var enrollment = new Enrollment(Guid.NewGuid(), Guid.NewGuid());
            _enrollmentRepository.Setup(r => r.GetByIdAsync(enrollment.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(enrollment);
            _attendanceSessionRepository.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((AttendanceSession?)null);

            await Assert.ThrowsAsync<NotFoundException>(() => new CreateAttendanceUseCase(
                _attendanceRepository.Object,
                _enrollmentRepository.Object,
                _attendanceSessionRepository.Object).ExecuteAsync(
                    new AttendanceRequest
                    {
                        EnrollmentId = enrollment.Id,
                        AttendanceSessionId = Guid.NewGuid(),
                        Date = new DateOnly(2025, 9, 1),
                        Status = AttendanceStatus.Present
                    },
                    CancellationToken.None));

            _attendanceRepository.Verify(
                r => r.AddAsync(It.IsAny<Attendance>(), It.IsAny<CancellationToken>()),
                Times.Never);
        }


        [Fact]
        public async Task Create_ShouldThrowConflict_WhenSessionBelongsToDifferentSection()
        {
            var enrollment = new Enrollment(Guid.NewGuid(), Guid.NewGuid());
            var session = new AttendanceSession(Guid.NewGuid(), new DateOnly(2025, 9, 1), new TimeOnly(8, 0));
            _enrollmentRepository.Setup(r => r.GetByIdAsync(enrollment.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(enrollment);
            _attendanceSessionRepository.Setup(r => r.GetByIdAsync(session.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(session);

            await Assert.ThrowsAsync<ConflictException>(() => new CreateAttendanceUseCase(
                _attendanceRepository.Object,
                _enrollmentRepository.Object,
                _attendanceSessionRepository.Object).ExecuteAsync(
                    new AttendanceRequest
                    {
                        EnrollmentId = enrollment.Id,
                        AttendanceSessionId = session.Id,
                        Date = session.SessionDate,
                        Status = AttendanceStatus.Present
                    },
                    CancellationToken.None));

            _attendanceRepository.Verify(
                r => r.AddAsync(It.IsAny<Attendance>(), It.IsAny<CancellationToken>()),
                Times.Never);
        }


        [Fact]
        public async Task Create_ShouldThrowConflict_WhenAttendanceDateDiffersFromSessionDate()
        {
            var sectionId = Guid.NewGuid();
            var enrollment = new Enrollment(Guid.NewGuid(), sectionId);
            var session = new AttendanceSession(sectionId, new DateOnly(2025, 9, 1), new TimeOnly(8, 0));
            _enrollmentRepository.Setup(r => r.GetByIdAsync(enrollment.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(enrollment);
            _attendanceSessionRepository.Setup(r => r.GetByIdAsync(session.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(session);

            await Assert.ThrowsAsync<ConflictException>(() => new CreateAttendanceUseCase(
                _attendanceRepository.Object,
                _enrollmentRepository.Object,
                _attendanceSessionRepository.Object).ExecuteAsync(
                    new AttendanceRequest
                    {
                        EnrollmentId = enrollment.Id,
                        AttendanceSessionId = session.Id,
                        Date = new DateOnly(2025, 9, 2),
                        Status = AttendanceStatus.Present
                    },
                    CancellationToken.None));

            _attendanceRepository.Verify(
                r => r.AddAsync(It.IsAny<Attendance>(), It.IsAny<CancellationToken>()),
                Times.Never);
        }

        [Fact]
        public async Task StudentAttendanceSummary_ShouldThrowNotFound_WhenStudentIsNotEnrolledInSection()
        {
            var studentId = Guid.NewGuid();
            _enrollmentRepository.Setup(r => r.GetByStudentAsync(studentId, It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<Enrollment>());

            await Assert.ThrowsAsync<NotFoundException>(() => new GetStudentAttendanceSummaryUseCase(
                _attendanceRepository.Object, _enrollmentRepository.Object).ExecuteAsync(studentId, Guid.NewGuid(), CancellationToken.None));

            _attendanceRepository.Verify(r => r.GetByStudentIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task CourseSectionAttendanceSummary_ShouldAggregateRecords_AndCountOnlyActiveEnrollments()
        {
            var section = new CourseSection(Guid.NewGuid(), Guid.NewGuid(), null, "A", null, 30);
            var activeEnrollment = new Enrollment(Guid.NewGuid(), section.Id);
            var cancelledEnrollment = new Enrollment(Guid.NewGuid(), section.Id);
            cancelledEnrollment.Cancel();

            _courseSectionRepository.Setup(repository => repository.GetByIdAsync(section.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(section);
            _enrollmentRepository.Setup(repository => repository.GetByCourseSectionAsync(section.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[] { activeEnrollment, cancelledEnrollment });
            _attendanceRepository.Setup(repository => repository.GetByCourseSectionIdAsync(section.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[]
                {
                    new Attendance(activeEnrollment.Id, new DateOnly(2025, 9, 1), AttendanceStatus.Present),
                    new Attendance(activeEnrollment.Id, new DateOnly(2025, 9, 2), AttendanceStatus.Absent),
                    new Attendance(activeEnrollment.Id, new DateOnly(2025, 9, 3), AttendanceStatus.Late),
                    new Attendance(activeEnrollment.Id, new DateOnly(2025, 9, 4), AttendanceStatus.Excused),
                    new Attendance(cancelledEnrollment.Id, new DateOnly(2025, 9, 5), AttendanceStatus.Present)
                });

            var result = await new GetCourseSectionAttendanceSummaryUseCase(
                _attendanceRepository.Object,
                _enrollmentRepository.Object,
                _courseSectionRepository.Object).ExecuteAsync(section.Id, CancellationToken.None);

            Assert.Equal(1, result.ActiveEnrollmentCount);
            Assert.Equal(5, result.TotalRecords);
            Assert.Equal(2, result.PresentCount);
            Assert.Equal(1, result.AbsentCount);
            Assert.Equal(1, result.LateCount);
            Assert.Equal(1, result.ExcusedCount);
            Assert.Equal(75m, result.AttendanceRate);
        }

        [Fact]
        public async Task CourseSectionAttendanceSummary_ShouldThrowNotFound_WhenSectionDoesNotExist()
        {
            _courseSectionRepository.Setup(repository => repository.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((CourseSection?)null);

            await Assert.ThrowsAsync<NotFoundException>(() => new GetCourseSectionAttendanceSummaryUseCase(
                _attendanceRepository.Object,
                _enrollmentRepository.Object,
                _courseSectionRepository.Object).ExecuteAsync(Guid.NewGuid(), CancellationToken.None));

            _attendanceRepository.Verify(repository => repository.GetByCourseSectionIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        }
[Fact]
        public async Task StudentAttendanceSummary_ShouldCalculateRate_AndExcludeExcusedRecords()
        {
            var studentId = Guid.NewGuid();
            var sectionId = Guid.NewGuid();
            var enrollment = new Enrollment(studentId, sectionId);
            _enrollmentRepository.Setup(r => r.GetByStudentAsync(studentId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[] { enrollment });
            _attendanceRepository.Setup(r => r.GetByStudentIdAsync(studentId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[]
                {
                    new Attendance(enrollment.Id, new DateOnly(2025, 9, 1), AttendanceStatus.Present),
                    new Attendance(enrollment.Id, new DateOnly(2025, 9, 2), AttendanceStatus.Present),
                    new Attendance(enrollment.Id, new DateOnly(2025, 9, 3), AttendanceStatus.Absent),
                    new Attendance(enrollment.Id, new DateOnly(2025, 9, 4), AttendanceStatus.Late),
                    new Attendance(enrollment.Id, new DateOnly(2025, 9, 5), AttendanceStatus.Excused)
                });

            var result = await new GetStudentAttendanceSummaryUseCase(
                _attendanceRepository.Object,
                _enrollmentRepository.Object).ExecuteAsync(studentId, sectionId, CancellationToken.None);

            Assert.Equal(5, result.TotalRecords);
            Assert.Equal(2, result.PresentCount);
            Assert.Equal(1, result.AbsentCount);
            Assert.Equal(1, result.LateCount);
            Assert.Equal(1, result.ExcusedCount);
            Assert.Equal(75m, result.AttendanceRate);
        }

                [Fact]
        public async Task CreateAttendanceSession_ShouldPersist_WhenDateIsWithinAcademicPeriod()
        {
            var period = new AcademicPeriod("2025-2026", "2025-2026", new DateOnly(2025, 9, 1), new DateOnly(2026, 6, 30));
            var section = new CourseSection(Guid.NewGuid(), period.Id, null, "A", null, 30);
            _courseSectionRepository.Setup(r => r.GetByIdAsync(section.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(section);
            _academicPeriodRepository.Setup(r => r.GetByIdAsync(period.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(period);
            _attendanceSessionRepository.Setup(r => r.AddAsync(It.IsAny<AttendanceSession>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((AttendanceSession session, CancellationToken _) => session);

            var result = await new CreateAttendanceSessionUseCase(
                _attendanceSessionRepository.Object,
                _courseSectionRepository.Object,
                _academicPeriodRepository.Object).ExecuteAsync(
                    new AttendanceSessionRequest
                    {
                        CourseSectionId = section.Id,
                        SessionDate = new DateOnly(2026, 1, 15),
                        StartTime = new TimeOnly(8, 0)
                    },
                    CancellationToken.None);

            Assert.Equal(section.Id, result.CourseSectionId);
            Assert.Equal(new DateOnly(2026, 1, 15), result.SessionDate);
            _attendanceSessionRepository.Verify(r => r.AddAsync(It.IsAny<AttendanceSession>(), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task CreateAttendanceSession_ShouldThrowConflict_WhenDateIsOutsideAcademicPeriod()
        {
            var period = new AcademicPeriod("2025-2026", "2025-2026", new DateOnly(2025, 9, 1), new DateOnly(2026, 6, 30));
            var section = new CourseSection(Guid.NewGuid(), period.Id, null, "A", null, 30);
            _courseSectionRepository.Setup(r => r.GetByIdAsync(section.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(section);
            _academicPeriodRepository.Setup(r => r.GetByIdAsync(period.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(period);

            await Assert.ThrowsAsync<ConflictException>(() => new CreateAttendanceSessionUseCase(
                _attendanceSessionRepository.Object,
                _courseSectionRepository.Object,
                _academicPeriodRepository.Object).ExecuteAsync(
                    new AttendanceSessionRequest
                    {
                        CourseSectionId = section.Id,
                        SessionDate = new DateOnly(2026, 7, 1),
                        StartTime = new TimeOnly(8, 0)
                    },
                    CancellationToken.None));

            _attendanceSessionRepository.Verify(r => r.AddAsync(It.IsAny<AttendanceSession>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Fact]
        public async Task CreateAttendanceSession_ShouldThrowNotFound_WhenAcademicPeriodIsInactiveOrMissing()
        {
            var section = new CourseSection(Guid.NewGuid(), Guid.NewGuid(), null, "A", null, 30);
            _courseSectionRepository.Setup(r => r.GetByIdAsync(section.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(section);
            _academicPeriodRepository.Setup(r => r.GetByIdAsync(section.AcademicPeriodId, It.IsAny<CancellationToken>()))
                .ReturnsAsync((AcademicPeriod?)null);

            await Assert.ThrowsAsync<NotFoundException>(() => new CreateAttendanceSessionUseCase(
                _attendanceSessionRepository.Object,
                _courseSectionRepository.Object,
                _academicPeriodRepository.Object).ExecuteAsync(
                    new AttendanceSessionRequest
                    {
                        CourseSectionId = section.Id,
                        SessionDate = new DateOnly(2026, 1, 15),
                        StartTime = new TimeOnly(8, 0)
                    },
                    CancellationToken.None));

            _attendanceSessionRepository.Verify(r => r.AddAsync(It.IsAny<AttendanceSession>(), It.IsAny<CancellationToken>()), Times.Never);
        }
[Fact]
        public async Task GetById_ShouldThrowNotFound_WhenMissing()
        {
            _attendanceRepository.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((Attendance?)null);

            await Assert.ThrowsAsync<NotFoundException>(() => new GetAttendanceByIdUseCase(_attendanceRepository.Object)
                .ExecuteAsync(Guid.NewGuid(), CancellationToken.None));
        }


        [Fact]
        public async Task Update_ShouldChangeStatusAndSave()
        {
            var attendance = new Attendance(Guid.NewGuid(), new DateOnly(2025, 9, 1), AttendanceStatus.Present);
            _attendanceRepository.Setup(r => r.GetByIdAsync(attendance.Id, It.IsAny<CancellationToken>())).ReturnsAsync(attendance);

            var result = await new UpdateAttendanceUseCase(_attendanceRepository.Object).ExecuteAsync(attendance.Id, AttendanceStatus.Excused, CancellationToken.None);

            Assert.Equal(AttendanceStatus.Excused, result.Status);
            _attendanceRepository.Verify(r => r.UpdateAsync(attendance, It.IsAny<CancellationToken>()), Times.Once);
        }
    }
}
