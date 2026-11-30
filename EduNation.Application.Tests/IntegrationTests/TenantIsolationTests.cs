using System.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using EduNation.Application.Abstractions.Tenancy;
using EduNation.Domain.Entities;
using EduNation.Domain.Entities.Finance;
using EduNation.Infrastructure.Persistence;

namespace EduNation.Application.Tests.Integration
{
    public class TenantIsolationTests : IDisposable
    {
        private readonly SqliteConnection _connection;
        private readonly DbContextOptions<ApplicationDbContext> _options;
        private readonly Guid _institutionA = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        private readonly Guid _institutionB = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");

        public TenantIsolationTests()
        {
            _connection = new SqliteConnection("Data Source=:memory:");
            _connection.Open();
            _options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseSqlite(_connection)
                .Options;

            using var context = CreateContext(_institutionA);
            context.Database.EnsureCreated();
            context.Institutions.Add(new Institution(_institutionA, "Institution A", "INST-A"));
            context.Institutions.Add(new Institution(_institutionB, "Institution B", "INST-B"));
            context.SaveChanges();
        }

        [Fact]
        public async Task InstitutionA_ShouldNotReadRecordsOwnedByInstitutionB()
        {
            var graphA = await SeedAcademicGraphAsync(_institutionA, "a");
            var graphB = await SeedAcademicGraphAsync(_institutionB, "b");

            await using var context = CreateContext(_institutionA);

            Assert.Equal(graphA.StudentId, Assert.Single(await context.Students.Select(student => student.Id).ToListAsync()));
            Assert.DoesNotContain(graphB.StudentId, await context.Students.Select(student => student.Id).ToListAsync());
            AssertVisibleGraph(context, graphA);
            AssertHiddenGraph(context, graphB);
            Assert.Empty(await context.Students.Where(student => student.Email.Contains("b@example.com")).ToListAsync());
        }

        [Fact]
        public async Task InstitutionB_ShouldNotReadRecordsOwnedByInstitutionA()
        {
            var graphA = await SeedAcademicGraphAsync(_institutionA, "a");
            var graphB = await SeedAcademicGraphAsync(_institutionB, "b");

            await using var context = CreateContext(_institutionB);

            Assert.Equal(graphB.StudentId, Assert.Single(await context.Students.Select(student => student.Id).ToListAsync()));
            Assert.DoesNotContain(graphA.StudentId, await context.Students.Select(student => student.Id).ToListAsync());
            AssertVisibleGraph(context, graphB);
            AssertHiddenGraph(context, graphA);
            Assert.Empty(await context.Students.Where(student => student.Email.Contains("a@example.com")).ToListAsync());
        }

        [Fact]
        public async Task Database_ShouldRejectRecordsWithoutInstitutionId()
        {
            var graph = await SeedAcademicGraphAsync(_institutionA, "required-tenant");

            await using (var writer = CreateContext(_institutionA))
            {
                var exception = await Assert.ThrowsAsync<SqliteException>(
                    () => writer.Database.ExecuteSqlInterpolatedAsync(
                        $"UPDATE Students SET InstitutionId = NULL WHERE Id = {graph.StudentId}"));

                Assert.Contains("NOT NULL constraint failed", exception.Message);
            }

            await using var verify = CreateContext(_institutionA);
            var student = await verify.Students.SingleAsync(item => item.Id == graph.StudentId);
            Assert.Equal(_institutionA, student.InstitutionId);
        }

        [Fact]
        public async Task NewRecords_ShouldReceiveTheActiveInstitution()
        {
            var student = new Student("Ana", "Lopez", "ana-new@example.com", new DateOnly(2005, 4, 12));

            await using (var context = CreateContext(_institutionA))
            {
                context.Students.Add(student);
                await context.SaveChangesAsync();
            }

            await using var verify = CreateContext(_institutionA);
            var saved = await verify.Students.SingleAsync(item => item.Id == student.Id);
            Assert.Equal(_institutionA, saved.InstitutionId);
        }

        [Fact]
        public async Task Client_ShouldNotAssignARecordToAnotherInstitution()
        {
            var student = new Student("Ana", "Lopez", "ana-client@example.com", new DateOnly(2005, 4, 12));

            await using (var context = CreateContext(_institutionA))
            {
                context.Students.Add(student);
                context.Entry(student).Property(nameof(Student.InstitutionId)).CurrentValue = _institutionB;
                context.SaveChanges();
            }

            await using var owner = CreateContext(_institutionA);
            var saved = await owner.Students.SingleAsync(item => item.Id == student.Id);
            Assert.Equal(_institutionA, saved.InstitutionId);

            await using var other = CreateContext(_institutionB);
            Assert.Null(await other.Students.SingleOrDefaultAsync(item => item.Id == student.Id));
        }

        [Fact]
        public async Task InstitutionId_ShouldNotChangeOnUpdate()
        {
            var graph = await SeedAcademicGraphAsync(_institutionA, "immutable");

            await using var context = CreateContext(_institutionA);
            var student = await context.Students.SingleAsync(item => item.Id == graph.StudentId);
            var exception = Assert.Throws<InvalidOperationException>(
                () => context.Entry(student).Property(nameof(Student.InstitutionId)).CurrentValue = _institutionB);

            Assert.Contains("is part of a key", exception.Message);
            await using var verify = CreateContext(_institutionA);
            var persisted = await verify.Students.SingleAsync(item => item.Id == graph.StudentId);
            Assert.Equal(_institutionA, persisted.InstitutionId);
        }

        [Fact]
        public async Task OtherInstitution_ShouldNotModifyOrDeleteAcademicRecords()
        {
            var graph = await SeedAcademicGraphAsync(_institutionA, "protected");

            await AssertCrossTenantWriteRejectedAsync(graph);

            await using var owner = CreateContext(_institutionA);
            Assert.Equal("Ana", (await owner.Students.SingleAsync(item => item.Id == graph.StudentId)).FirstName);
            Assert.Equal(EnrollmentStatus.Active, (await owner.Enrollments.SingleAsync(item => item.Id == graph.EnrollmentId)).Status);
            AssertVisibleGraph(owner, graph);
        }

        [Fact]
        public async Task SuperAdminWithoutActiveInstitution_ShouldNotOperateOnInstitutionalData()
        {
            var graph = await SeedAcademicGraphAsync(_institutionA, "super");

            await using var context = CreateContext(institutionId: null, isSuperAdmin: true);

            Assert.Empty(await context.Students.ToListAsync());
            Assert.Empty(await context.Teachers.ToListAsync());
            Assert.Empty(await context.Courses.ToListAsync());
            Assert.Empty(await context.AcademicPeriods.ToListAsync());
            Assert.Empty(await context.CourseSections.ToListAsync());
            Assert.Empty(await context.Enrollments.ToListAsync());
            Assert.Empty(await context.Attendances.ToListAsync());
            Assert.Empty(await context.Evaluations.ToListAsync());
            Assert.Empty(await context.Grades.ToListAsync());
            Assert.Null(await context.Students.SingleOrDefaultAsync(student => student.Id == graph.StudentId));

            context.Students.Add(new Student("Super", "Admin", "super-admin@example.com", new DateOnly(2004, 1, 1)));
            var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => context.SaveChangesAsync());
            Assert.Equal("A valid institutional context is required.", exception.Message);
        }

        [Fact]
        public async Task UserWithoutActiveInstitution_ShouldNotReadOrWriteInstitutionalData()
        {
            await SeedAcademicGraphAsync(_institutionA, "no-active-tenant");

            await using var context = CreateContext(institutionId: null);

            Assert.Empty(await context.Students.ToListAsync());
            Assert.Empty(await context.Teachers.ToListAsync());
            Assert.Empty(await context.Courses.ToListAsync());
            Assert.Empty(await context.AcademicPeriods.ToListAsync());

            context.Students.Add(
                new Student("Normal", "User", "normal-user@example.com", new DateOnly(2004, 1, 1)));

            var exception = await Assert.ThrowsAsync<InvalidOperationException>(
                () => context.SaveChangesAsync());

            Assert.Equal("A valid institutional context is required.", exception.Message);
        }

        [Fact]
        public async Task EmptyInstitutionId_ShouldNotWriteInstitutionalData()
        {
            await SeedAcademicGraphAsync(_institutionA, "empty-tenant");

            await using var context = CreateContext(Guid.Empty);

            Assert.Empty(await context.Students.ToListAsync());

            context.Students.Add(
                new Student("Empty", "Tenant", "empty-tenant@example.com", new DateOnly(2004, 1, 1)));

            var exception = await Assert.ThrowsAsync<InvalidOperationException>(
                () => context.SaveChangesAsync());

            Assert.Equal("A valid institutional context is required.", exception.Message);
        }
        [Fact]
        public async Task AcademicIdentifiers_ShouldBeUniqueWithinEachInstitution()
        {
            await using (var institutionA = CreateContext(_institutionA))
            {
                institutionA.Students.Add(
                    new Student("Ana", "Lopez", "shared@example.com", new DateOnly(2005, 4, 12)));
                institutionA.Teachers.Add(
                    new Teacher("Luis", "Perez", "shared-teacher@example.com"));
                institutionA.Courses.Add(new Course("SHARED", "Shared course", null, 3));
                institutionA.AcademicPeriods.Add(
                    new AcademicPeriod("First Period", "SHARED", new DateOnly(2026, 1, 10), new DateOnly(2026, 6, 20)));
                await institutionA.SaveChangesAsync();
            }

            await using (var institutionB = CreateContext(_institutionB))
            {
                institutionB.Students.Add(
                    new Student("Maria", "Perez", "shared@example.com", new DateOnly(2006, 5, 10)));
                institutionB.Teachers.Add(
                    new Teacher("Pedro", "Diaz", "shared-teacher@example.com"));
                institutionB.Courses.Add(new Course("SHARED", "Shared course", null, 3));
                institutionB.AcademicPeriods.Add(
                    new AcademicPeriod("First Period", "SHARED", new DateOnly(2026, 1, 10), new DateOnly(2026, 6, 20)));
                await institutionB.SaveChangesAsync();
            }

            await using var verifyA = CreateContext(_institutionA);
            await using var verifyB = CreateContext(_institutionB);

            Assert.Single(await verifyA.Students.ToListAsync());
            Assert.Single(await verifyB.Students.ToListAsync());
            Assert.Single(await verifyA.Teachers.ToListAsync());
            Assert.Single(await verifyB.Teachers.ToListAsync());
            Assert.Single(await verifyA.Courses.ToListAsync());
            Assert.Single(await verifyB.Courses.ToListAsync());
            Assert.Single(await verifyA.AcademicPeriods.ToListAsync());
            Assert.Single(await verifyB.AcademicPeriods.ToListAsync());
        }
        [Fact]
        public async Task CourseSection_ShouldNotReferenceCourseFromAnotherInstitution()
        {
            var graphA = await SeedAcademicGraphAsync(_institutionA, "section-course-a");
            var graphB = await SeedAcademicGraphAsync(_institutionB, "section-course-b");

            await using var context = CreateContext(_institutionB);
            var invalidSection = new CourseSection(
                graphA.CourseId, graphB.AcademicPeriodId, graphB.TeacherId, "CROSS", "Cross tenant", 20);
            invalidSection.AssignInstitutionSubject(graphB.InstitutionSubjectId);
            context.CourseSections.Add(invalidSection);

            await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
        }

        [Fact]
        public async Task CourseSection_ShouldNotReferenceAcademicPeriodFromAnotherInstitution()
        {
            var graphA = await SeedAcademicGraphAsync(_institutionA, "section-period-a");
            var graphB = await SeedAcademicGraphAsync(_institutionB, "section-period-b");

            await using var context = CreateContext(_institutionB);
            var invalidSection = new CourseSection(
                graphB.CourseId, graphA.AcademicPeriodId, graphB.TeacherId, "CROSS-PERIOD", "Cross tenant", 20);
            invalidSection.AssignInstitutionSubject(graphB.InstitutionSubjectId);
            context.CourseSections.Add(invalidSection);

            await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
        }

        [Fact]
        public async Task CourseSection_ShouldNotReferenceTeacherFromAnotherInstitution()
        {
            var graphA = await SeedAcademicGraphAsync(_institutionA, "section-teacher-a");
            var graphB = await SeedAcademicGraphAsync(_institutionB, "section-teacher-b");

            await using var context = CreateContext(_institutionB);
            var invalidSection = new CourseSection(
                graphB.CourseId, graphB.AcademicPeriodId, graphA.TeacherId, "CROSS-TEACHER", "Cross tenant", 20);
            invalidSection.AssignInstitutionSubject(graphB.InstitutionSubjectId);
            context.CourseSections.Add(invalidSection);

            await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
        }
        [Fact]
        public async Task Enrollment_ShouldNotReferenceStudentFromAnotherInstitution()
        {
            var graphA = await SeedAcademicGraphAsync(_institutionA, "enrollment-student-a");
            var graphB = await SeedAcademicGraphAsync(_institutionB, "enrollment-student-b");

            await using var context = CreateContext(_institutionB);
            context.Enrollments.Add(new Enrollment(graphA.StudentId, graphB.CourseSectionId));

            await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
        }

        [Fact]
        public async Task Enrollment_ShouldNotReferenceCourseSectionFromAnotherInstitution()
        {
            var graphA = await SeedAcademicGraphAsync(_institutionA, "enrollment-section-a");
            var graphB = await SeedAcademicGraphAsync(_institutionB, "enrollment-section-b");

            await using var context = CreateContext(_institutionB);
            context.Enrollments.Add(new Enrollment(graphB.StudentId, graphA.CourseSectionId));

            await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
        }
        [Fact]
        public async Task Attendance_ShouldNotReferenceEnrollmentFromAnotherInstitution()
        {
            var graphA = await SeedAcademicGraphAsync(_institutionA, "attendance-enrollment-a");
            await SeedAcademicGraphAsync(_institutionB, "attendance-enrollment-b");

            await using var context = CreateContext(_institutionB);
            context.Attendances.Add(new Attendance(
                graphA.EnrollmentId, new DateOnly(2026, 4, 2), AttendanceStatus.Present));

            await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
        }

        [Fact]
        public async Task Evaluation_ShouldNotReferenceCourseSectionFromAnotherInstitution()
        {
            var graphA = await SeedAcademicGraphAsync(_institutionA, "evaluation-section-a");
            await SeedAcademicGraphAsync(_institutionB, "evaluation-section-b");

            await using var context = CreateContext(_institutionB);
            context.Evaluations.Add(new Evaluation(
                graphA.CourseSectionId, "Cross tenant", null, 100, 20, new DateOnly(2026, 4, 2)));

            await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
        }

        [Fact]
        public async Task Grade_ShouldNotReferenceEvaluationFromAnotherInstitution()
        {
            var graphA = await SeedAcademicGraphAsync(_institutionA, "grade-evaluation-a");
            var graphB = await SeedAcademicGraphAsync(_institutionB, "grade-evaluation-b");

            await using var context = CreateContext(_institutionB);
            context.Grades.Add(new Grade(graphA.EvaluationId, graphB.EnrollmentId, 80, null));

            await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
        }

        [Fact]
        public async Task Grade_ShouldNotReferenceEnrollmentFromAnotherInstitution()
        {
            var graphA = await SeedAcademicGraphAsync(_institutionA, "grade-enrollment-a");
            var graphB = await SeedAcademicGraphAsync(_institutionB, "grade-enrollment-b");

            await using var context = CreateContext(_institutionB);
            context.Grades.Add(new Grade(graphB.EvaluationId, graphA.EnrollmentId, 80, null));

            await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
        }
        [Fact]
        public async Task ChangingTheActiveInstitution_ShouldChangeTheVisibleRecords()
        {
            var graphA = await SeedAcademicGraphAsync(_institutionA, "switch-a");
            var graphB = await SeedAcademicGraphAsync(_institutionB, "switch-b");
            var tenant = new MutableTenantContext { InstitutionId = _institutionA, IsSuperAdmin = true };

            await using var context = new ApplicationDbContext(_options, tenant);

            Assert.Equal(graphA.StudentId, Assert.Single(await context.Students.Select(student => student.Id).ToListAsync()));

            tenant.InstitutionId = _institutionB;

            Assert.Equal(graphB.StudentId, Assert.Single(await context.Students.Select(student => student.Id).ToListAsync()));
            Assert.DoesNotContain(graphA.StudentId, await context.Students.Select(student => student.Id).ToListAsync());

            tenant.InstitutionId = null;
            tenant.IsSuperAdmin = true;

            Assert.Empty(await context.Students.ToListAsync());
        }

        public void Dispose()
        {
            _connection.Dispose();
        }

        private ApplicationDbContext CreateContext(Guid? institutionId, bool isSuperAdmin = false)
            => new(_options, new DefaultTenantContext(institutionId, isSuperAdmin));

        private async Task<AcademicGraph> SeedAcademicGraphAsync(Guid institutionId, string suffix)
        {
            var student = new Student("Ana", "Lopez", $"ana-{suffix}@example.com", new DateOnly(2005, 4, 12));
            var teacher = new Teacher("Luis", "Perez", $"luis-{suffix}@example.com");
            var course = new Course($"C-{suffix}", $"Course {suffix}", "Description", 3);
            var period = new AcademicPeriod($"Period {suffix}", $"P-{suffix}", new DateOnly(2026, 1, 10), new DateOnly(2026, 6, 20));

            await using (var context = CreateContext(institutionId))
            {
                context.AddRange(student, teacher, course, period);
                await context.SaveChangesAsync();

                                var catalogSubject = await context.SubjectCatalogItems.SingleOrDefaultAsync(item => item.Code == "TENANT-TEST-GENERAL");
                if (catalogSubject is null)
                {
                    catalogSubject = new SubjectCatalogItem("TENANT-TEST-GENERAL", "Tenant test subject");
                    context.SubjectCatalogItems.Add(catalogSubject);
                    await context.SaveChangesAsync();
                }
                var institutionSubject = new InstitutionSubject(catalogSubject.Id, "Tenant test subject");
                context.InstitutionSubjects.Add(institutionSubject);
                await context.SaveChangesAsync();

                var section = new CourseSection(course.Id, period.Id, teacher.Id, "SEC", "Morning", 25);
                section.AssignInstitutionSubject(institutionSubject.Id);
                context.CourseSections.Add(section);
                await context.SaveChangesAsync();

                var enrollment = new Enrollment(student.Id, section.Id);
                context.Enrollments.Add(enrollment);
                await context.SaveChangesAsync();

                var attendance = new Attendance(enrollment.Id, new DateOnly(2026, 2, 2), AttendanceStatus.Present);
                var evaluation = new Evaluation(section.Id, "Quiz", null, 100, 20, new DateOnly(2026, 3, 1));
                context.AddRange(attendance, evaluation);
                await context.SaveChangesAsync();

                var grade = new Grade(evaluation.Id, enrollment.Id, 95, "Good");
                context.Grades.Add(grade);
                await context.SaveChangesAsync();

                return new AcademicGraph(
                    student.Id,
                    teacher.Id,
                    course.Id,
                    period.Id,
                    section.Id,
                    institutionSubject.Id,
                    enrollment.Id,
                    attendance.Id,
                    evaluation.Id,
                    grade.Id);
            }
        }

        [Fact]
        public async Task FinancialReceiptsAllocationsAndAdjustments_ShouldBeImmutable()
        {
            var payment = new StudentPayment(Guid.NewGuid(), 100m, "DOP", PaymentMethod.Cash,
                new DateOnly(2026, 11, 30), "cashier-user", null, null);
            var allocation = new PaymentAllocation(Guid.NewGuid(), Guid.NewGuid(), 25m);
            var adjustment = new StudentChargeAdjustment(Guid.NewGuid(), ChargeAdjustmentType.Discount,
                10m, "Approved discount", "admin-user");

            await AssertFinancialEntryImmutableAsync(payment, delete: false);
            await AssertFinancialEntryImmutableAsync(payment, delete: true);
            await AssertFinancialEntryImmutableAsync(allocation, delete: false);
            await AssertFinancialEntryImmutableAsync(allocation, delete: true);
            await AssertFinancialEntryImmutableAsync(adjustment, delete: false);
            await AssertFinancialEntryImmutableAsync(adjustment, delete: true);
        }

        private async Task AssertFinancialEntryImmutableAsync(object entity, bool delete)
        {
            entity.GetType().GetProperty("InstitutionId")?.SetValue(entity, _institutionA);
            await using var context = CreateContext(_institutionA);
            context.Attach(entity);
            context.Entry(entity).State = delete ? EntityState.Deleted : EntityState.Modified;

            var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => context.SaveChangesAsync());
            Assert.Contains("immutable", exception.Message, StringComparison.OrdinalIgnoreCase);
        }

        private async Task AssertCrossTenantWriteRejectedAsync(AcademicGraph graph)
        {
            await using (var context = CreateContext(_institutionB))
            {
                var student = await context.Students.IgnoreQueryFilters().SingleAsync(item => item.Id == graph.StudentId);
                student.UpdatePersonalInfo("Changed", student.LastName, student.Email, student.DateOfBirth);
                var teacher = await context.Teachers.IgnoreQueryFilters().SingleAsync(item => item.Id == graph.TeacherId);
                teacher.UpdatePersonalInfo("Changed", teacher.LastName, teacher.Email);
                var course = await context.Courses.IgnoreQueryFilters().SingleAsync(item => item.Id == graph.CourseId);
                course.Update("C-X", "Changed", course.Description, course.Credits);
                var period = await context.AcademicPeriods.IgnoreQueryFilters().SingleAsync(item => item.Id == graph.AcademicPeriodId);
                period.Update("Changed", "P-X", period.StartDate, period.EndDate);
                var section = await context.CourseSections.IgnoreQueryFilters().SingleAsync(item => item.Id == graph.CourseSectionId);
                section.Update(section.CourseId, section.AcademicPeriodId, section.TeacherId, "ZZ", "Changed", section.Capacity);
                var enrollment = await context.Enrollments.IgnoreQueryFilters().SingleAsync(item => item.Id == graph.EnrollmentId);
                enrollment.Cancel();
                var attendance = await context.Attendances.IgnoreQueryFilters().SingleAsync(item => item.Id == graph.AttendanceId);
                attendance.UpdateStatus(AttendanceStatus.Absent);
                var evaluation = await context.Evaluations.IgnoreQueryFilters().SingleAsync(item => item.Id == graph.EvaluationId);
                evaluation.Update("Changed", evaluation.Description, evaluation.MaxScore, evaluation.Weight, evaluation.EvaluationDate);
                var grade = await context.Grades.IgnoreQueryFilters().SingleAsync(item => item.Id == graph.GradeId);
                grade.Update(10, "Changed");

                var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => context.SaveChangesAsync());
                Assert.Equal("Cross-tenant operation is not allowed.", exception.Message);
            }

            await using (var context = CreateContext(_institutionB))
            {
                context.Students.Remove(await context.Students.IgnoreQueryFilters().SingleAsync(item => item.Id == graph.StudentId));
                context.Teachers.Remove(await context.Teachers.IgnoreQueryFilters().SingleAsync(item => item.Id == graph.TeacherId));
                context.Courses.Remove(await context.Courses.IgnoreQueryFilters().SingleAsync(item => item.Id == graph.CourseId));
                context.AcademicPeriods.Remove(await context.AcademicPeriods.IgnoreQueryFilters().SingleAsync(item => item.Id == graph.AcademicPeriodId));
                context.CourseSections.Remove(await context.CourseSections.IgnoreQueryFilters().SingleAsync(item => item.Id == graph.CourseSectionId));
                context.Enrollments.Remove(await context.Enrollments.IgnoreQueryFilters().SingleAsync(item => item.Id == graph.EnrollmentId));
                context.Attendances.Remove(await context.Attendances.IgnoreQueryFilters().SingleAsync(item => item.Id == graph.AttendanceId));
                context.Evaluations.Remove(await context.Evaluations.IgnoreQueryFilters().SingleAsync(item => item.Id == graph.EvaluationId));
                context.Grades.Remove(await context.Grades.IgnoreQueryFilters().SingleAsync(item => item.Id == graph.GradeId));

                var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => context.SaveChangesAsync());
                Assert.Equal("Cross-tenant operation is not allowed.", exception.Message);
            }
        }

        private static void AssertVisibleGraph(ApplicationDbContext context, AcademicGraph graph)
        {
            Assert.True(context.Students.Any(item => item.Id == graph.StudentId));
            Assert.True(context.Teachers.Any(item => item.Id == graph.TeacherId));
            Assert.True(context.Courses.Any(item => item.Id == graph.CourseId));
            Assert.True(context.AcademicPeriods.Any(item => item.Id == graph.AcademicPeriodId));
            Assert.True(context.CourseSections.Any(item => item.Id == graph.CourseSectionId));
            Assert.True(context.Enrollments.Any(item => item.Id == graph.EnrollmentId));
            Assert.True(context.Attendances.Any(item => item.Id == graph.AttendanceId));
            Assert.True(context.Evaluations.Any(item => item.Id == graph.EvaluationId));
            Assert.True(context.Grades.Any(item => item.Id == graph.GradeId));
        }

        private static void AssertHiddenGraph(ApplicationDbContext context, AcademicGraph graph)
        {
            Assert.False(context.Students.Any(item => item.Id == graph.StudentId));
            Assert.False(context.Teachers.Any(item => item.Id == graph.TeacherId));
            Assert.False(context.Courses.Any(item => item.Id == graph.CourseId));
            Assert.False(context.AcademicPeriods.Any(item => item.Id == graph.AcademicPeriodId));
            Assert.False(context.CourseSections.Any(item => item.Id == graph.CourseSectionId));
            Assert.False(context.Enrollments.Any(item => item.Id == graph.EnrollmentId));
            Assert.False(context.Attendances.Any(item => item.Id == graph.AttendanceId));
            Assert.False(context.Evaluations.Any(item => item.Id == graph.EvaluationId));
            Assert.False(context.Grades.Any(item => item.Id == graph.GradeId));
        }

        private sealed class MutableTenantContext : ITenantContext
        {
            public string? UserId => null;

            public Guid? InstitutionId { get; set; }
            public bool IsSuperAdmin { get; set; }
            public IReadOnlyCollection<Guid> AllowedInstitutionIds { get; set; } = Array.Empty<Guid>();
        }

        private sealed record AcademicGraph(
            Guid StudentId,
            Guid TeacherId,
            Guid CourseId,
            Guid AcademicPeriodId,
            Guid CourseSectionId,
            Guid InstitutionSubjectId,
            Guid EnrollmentId,
            Guid AttendanceId,
            Guid EvaluationId,
            Guid GradeId);
    }
}
