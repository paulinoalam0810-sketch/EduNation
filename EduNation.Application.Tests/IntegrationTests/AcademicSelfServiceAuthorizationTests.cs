using System.Net;
using System.Text;
using System.Text.Json;
using EduNation.Application.Tests.Infrastructure;
using EduNation.Domain.Entities;
using EduNation.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EduNation.Application.Tests.Integration;

public sealed class AcademicSelfServiceAuthorizationTests : IClassFixture<CustomWebApplicationFactory>
{
    private static readonly Guid InstitutionId = Guid.Parse("00000000-0000-0000-0000-000000000001");
    private readonly CustomWebApplicationFactory _factory;

    public AcademicSelfServiceAuthorizationTests(CustomWebApplicationFactory factory) => _factory = factory;

    [Fact]
    public async Task RestrictedAcademicRoles_CannotUseInstitutionWideGradeOrAttendanceEndpoints()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var membership = await db.UserInstitutions.SingleAsync(item =>
            item.UserId == "integration-test-user" && item.InstitutionId == InstitutionId);
        var testOperatorRole = await db.InstitutionRoles.SingleAsync(item =>
            item.InstitutionId == InstitutionId && item.NormalizedName == "TESTOPERATOR");

        foreach (var roleName in new[] { "Student", "Teacher", "Guardian" })
        {
            var targetRole = await db.InstitutionRoles.SingleAsync(item =>
                item.InstitutionId == InstitutionId && item.NormalizedName == roleName.ToUpperInvariant());
            var currentAssignment = await db.UserInstitutionRoles.SingleAsync(item =>
                item.UserId == "integration-test-user" && item.InstitutionId == InstitutionId);

            db.UserInstitutionRoles.Remove(currentAssignment);
            db.UserInstitutionRoles.Add(new UserInstitutionRole("integration-test-user", InstitutionId, targetRole.Id));
            db.Entry(membership).Property(nameof(UserInstitution.Role)).CurrentValue = roleName;
            db.Entry(membership).Property(nameof(UserInstitution.AccountType)).CurrentValue = roleName switch
            {
                "Student" => "Student",
                "Teacher" => "Teacher",
                "Guardian" => "Guardian",
                _ => "Staff"
            };
            await db.SaveChangesAsync();

            using (var client = _factory.CreateAuthenticatedClient(roleName, InstitutionId))
            {
                using var gradesRead = await client.GetAsync("/api/grades/search");
                using var attendanceRead = await client.GetAsync("/api/attendances/search");
                using var gradesManage = await client.PostAsync("/api/grades",
                    new StringContent("{}", Encoding.UTF8, "application/json"));
                using var attendanceManage = await client.PostAsync("/api/attendances",
                    new StringContent("{}", Encoding.UTF8, "application/json"));
                using var academicReport = await client.GetAsync($"/api/reports/academic-periods/{Guid.NewGuid()}/academic");
                using var attendanceReport = await client.GetAsync($"/api/reports/academic-periods/{Guid.NewGuid()}/attendance");

                Assert.Equal(HttpStatusCode.Forbidden, gradesRead.StatusCode);
                Assert.Equal(HttpStatusCode.Forbidden, attendanceRead.StatusCode);
                Assert.Equal(HttpStatusCode.Forbidden, gradesManage.StatusCode);
                Assert.Equal(HttpStatusCode.Forbidden, attendanceManage.StatusCode);
                Assert.Equal(HttpStatusCode.Forbidden, academicReport.StatusCode);
                Assert.Equal(HttpStatusCode.Forbidden, attendanceReport.StatusCode);
            }

            var assignment = await db.UserInstitutionRoles.SingleAsync(item =>
                item.UserId == "integration-test-user"
                && item.InstitutionId == InstitutionId
                && item.InstitutionRoleId == targetRole.Id);
            db.UserInstitutionRoles.Remove(assignment);
            db.UserInstitutionRoles.Add(new UserInstitutionRole(
                "integration-test-user", InstitutionId, testOperatorRole.Id));
            db.Entry(membership).Property(nameof(UserInstitution.Role)).CurrentValue = "TestOperator";
            db.Entry(membership).Property(nameof(UserInstitution.AccountType)).CurrentValue = "Staff";
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    public async Task SelfServiceRoutes_ResolveIdentityAndRejectUnassignedOrUnapprovedRecords()
    {
        const string userEmail = "integration-test-user@edunation.test";
        var student = new Student("Linked", "Learner", userEmail, DateOnly.FromDateTime(DateTime.UtcNow.AddYears(-12)));
        var otherStudent = new Student("Other", "Learner", "other.student@edunation.test",
            DateOnly.FromDateTime(DateTime.UtcNow.AddYears(-13)));
        var teacher = new Teacher("Assigned", "Teacher", userEmail);
        var otherTeacher = new Teacher("Other", "Teacher", "other.teacher@edunation.test");
        var guardian = new Guardian("Linked", "Guardian", userEmail);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var period = new AcademicPeriod("Self-service test period", "SELF-" + Guid.NewGuid().ToString("N")[..8],
            today.AddDays(-30), today.AddDays(30));
        var course = new Course("SELF-" + Guid.NewGuid().ToString("N")[..8], "Self-service course", null, 3);
        var catalogSubject = new SubjectCatalogItem("SELF-" + Guid.NewGuid().ToString("N")[..8], "Self-service subject");
        var institutionSubject = new InstitutionSubject(catalogSubject.Id, "Self-service subject");
        var section = new CourseSection(course.Id, period.Id, otherTeacher.Id, "SELF-" + Guid.NewGuid().ToString("N")[..8],
            "Unassigned to current teacher", 30);
        section.AssignInstitutionSubject(institutionSubject.Id);
        var foreignSection = new CourseSection(course.Id, period.Id, otherTeacher.Id, "SELF-" + Guid.NewGuid().ToString("N")[..8],
            "Another student's section", 30);
        foreignSection.AssignInstitutionSubject(institutionSubject.Id);
        var assignedSection = new CourseSection(course.Id, period.Id, teacher.Id, "SELF-" + Guid.NewGuid().ToString("N")[..8],
            "Assigned to current teacher", 30);
        assignedSection.AssignInstitutionSubject(institutionSubject.Id);
        var enrollment = new Enrollment(student.Id, section.Id);
        var assignedEnrollment = new Enrollment(student.Id, assignedSection.Id);
        var foreignEnrollment = new Enrollment(otherStudent.Id, foreignSection.Id);
        var evaluation = new Evaluation(assignedSection.Id, "Assigned evaluation", null, 100, 100, today);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        db.Students.AddRange(student, otherStudent);
        db.Teachers.AddRange(teacher, otherTeacher);
        db.Guardians.Add(guardian);
        db.AcademicPeriods.Add(period);
        db.Courses.Add(course);
        db.SubjectCatalogItems.Add(catalogSubject);
        db.InstitutionSubjects.Add(institutionSubject);
        db.CourseSections.AddRange(section, foreignSection, assignedSection);
        db.Enrollments.AddRange(enrollment, foreignEnrollment, assignedEnrollment);
        db.Evaluations.Add(evaluation);
        var guardianLink = new StudentGuardian(student.Id, guardian.Id, "Parent");
        db.StudentGuardians.Add(guardianLink);
        await db.SaveChangesAsync();

        using (var reportClient = _factory.CreateAuthenticatedClient("TestOperator", InstitutionId))
        {
            using var academicReportResponse = await reportClient.GetAsync(
                $"/api/reports/academic-periods/{period.Id}/academic");
            using var attendanceReportResponse = await reportClient.GetAsync(
                $"/api/reports/academic-periods/{period.Id}/attendance");

            Assert.Equal(HttpStatusCode.OK, academicReportResponse.StatusCode);
            Assert.Equal(HttpStatusCode.OK, attendanceReportResponse.StatusCode);

            using var academicReport = JsonDocument.Parse(await academicReportResponse.Content.ReadAsStringAsync());
            Assert.Equal(3, academicReport.RootElement.GetProperty("activeCourseSections").GetInt32());
            Assert.Equal(3, academicReport.RootElement.GetProperty("activeEnrollments").GetInt32());
            Assert.Equal(2, academicReport.RootElement.GetProperty("activeStudents").GetInt32());
            Assert.Equal(3, academicReport.RootElement.GetProperty("enrollmentsPendingGrades").GetInt32());

            using var attendanceReport = JsonDocument.Parse(await attendanceReportResponse.Content.ReadAsStringAsync());
            Assert.Equal(3, attendanceReport.RootElement.GetProperty("activeCourseSections").GetInt32());
            Assert.Equal(3, attendanceReport.RootElement.GetProperty("activeEnrollments").GetInt32());
            Assert.Equal(0, attendanceReport.RootElement.GetProperty("totalAttendanceRecords").GetInt32());
            Assert.Equal(JsonValueKind.Null, attendanceReport.RootElement.GetProperty("attendanceRate").ValueKind);
        }

        var membership = await db.UserInstitutions.SingleAsync(item =>
            item.UserId == "integration-test-user" && item.InstitutionId == InstitutionId);
        var operatorRole = await db.InstitutionRoles.SingleAsync(item =>
            item.InstitutionId == InstitutionId && item.NormalizedName == "TESTOPERATOR");

        async Task SwitchRoleAsync(string roleName)
        {
            var role = await db.InstitutionRoles.SingleAsync(item =>
                item.InstitutionId == InstitutionId && item.NormalizedName == roleName.ToUpperInvariant());
            var assignment = await db.UserInstitutionRoles.SingleAsync(item =>
                item.UserId == "integration-test-user" && item.InstitutionId == InstitutionId);
            db.UserInstitutionRoles.Remove(assignment);
            db.UserInstitutionRoles.Add(new UserInstitutionRole("integration-test-user", InstitutionId, role.Id));
            db.Entry(membership).Property(nameof(UserInstitution.Role)).CurrentValue = roleName;
            db.Entry(membership).Property(nameof(UserInstitution.AccountType)).CurrentValue = roleName switch
            {
                "Student" => "Student",
                "Teacher" => "Teacher",
                "Guardian" => "Guardian",
                _ => "Staff"
            };
            await db.SaveChangesAsync();
        }

        try
        {
            await SwitchRoleAsync("Student");
            using (var studentClient = _factory.CreateAuthenticatedClient("Student", InstitutionId))
            {
                using var sections = await studentClient.GetAsync("/api/my-academic/student/sections");
                using var studentSchedule = await studentClient.GetAsync("/api/my-academic/student/schedule");
                using var ownResult = await studentClient.GetAsync(
                    $"/api/my-academic/student/sections/{section.Id}/results");
                using var ownFinanceStatement = await studentClient.GetAsync("/api/my-finance/student/statement");
                using var anotherStudentSection = await studentClient.GetAsync(
                    $"/api/my-academic/student/sections/{foreignSection.Id}/results");
                Assert.Equal(HttpStatusCode.OK, sections.StatusCode);
                Assert.Equal(HttpStatusCode.OK, studentSchedule.StatusCode);
                Assert.Equal(HttpStatusCode.OK, ownResult.StatusCode);
                Assert.Equal(HttpStatusCode.OK, ownFinanceStatement.StatusCode);
                Assert.Equal(HttpStatusCode.NotFound, anotherStudentSection.StatusCode);
            }

            await SwitchRoleAsync("Guardian");
            using (var guardianClient = _factory.CreateAuthenticatedClient("Guardian", InstitutionId))
            {
                using var linkedStudents = await guardianClient.GetAsync("/api/my-academic/guardian/students");
                using var unapprovedSchedule = await guardianClient.GetAsync(
                    $"/api/my-academic/guardian/students/{student.Id}/schedule");
                using var unapprovedSections = await guardianClient.GetAsync(
                    $"/api/my-academic/guardian/students/{student.Id}/sections");
                using var unapprovedResult = await guardianClient.GetAsync(
                    $"/api/my-academic/guardian/students/{student.Id}/sections/{section.Id}/results");
                using var unapprovedFinance = await guardianClient.GetAsync(
                    $"/api/my-finance/guardian/students/{student.Id}/statement");
                Assert.Equal(HttpStatusCode.OK, linkedStudents.StatusCode);
                Assert.Equal(HttpStatusCode.NotFound, unapprovedSchedule.StatusCode);
                Assert.Equal(HttpStatusCode.NotFound, unapprovedSections.StatusCode);
                Assert.Equal(HttpStatusCode.NotFound, unapprovedResult.StatusCode);
                Assert.Equal(HttpStatusCode.NotFound, unapprovedFinance.StatusCode);

                guardianLink.Approve();
                await db.SaveChangesAsync();
                using var approvedSections = await guardianClient.GetAsync(
                    $"/api/my-academic/guardian/students/{student.Id}/sections");
                using var approvedSchedule = await guardianClient.GetAsync(
                    $"/api/my-academic/guardian/students/{student.Id}/schedule");
                using var approvedResult = await guardianClient.GetAsync(
                    $"/api/my-academic/guardian/students/{student.Id}/sections/{section.Id}/results");
                using var approvedFinance = await guardianClient.GetAsync(
                    $"/api/my-finance/guardian/students/{student.Id}/statement");
                Assert.Equal(HttpStatusCode.OK, approvedSections.StatusCode);
                Assert.Equal(HttpStatusCode.OK, approvedSchedule.StatusCode);
                using var sectionList = JsonDocument.Parse(await approvedSections.Content.ReadAsStringAsync());
                Assert.Contains(sectionList.RootElement.EnumerateArray(), item =>
                    item.GetProperty("id").GetString() == section.Id.ToString());
                Assert.Equal(HttpStatusCode.OK, approvedResult.StatusCode);
                Assert.Equal(HttpStatusCode.OK, approvedFinance.StatusCode);
            }

            await SwitchRoleAsync("Teacher");
            using (var teacherClient = _factory.CreateAuthenticatedClient("Teacher", InstitutionId))
            {
                using var sections = await teacherClient.GetAsync("/api/my-academic/teacher/sections");
                using var teacherSchedule = await teacherClient.GetAsync("/api/my-academic/teacher/schedule");
                using var unassignedReport = await teacherClient.GetAsync(
                    $"/api/my-academic/teacher/sections/{section.Id}/report");
                using var unassignedAttendance = await teacherClient.PostAsync(
                    $"/api/my-academic/teacher/sections/{section.Id}/attendance",
                    new StringContent("{}", Encoding.UTF8, "application/json"));
                using var unassignedGrade = await teacherClient.PostAsync(
                    $"/api/my-academic/teacher/sections/{section.Id}/grades",
                    new StringContent("{}", Encoding.UTF8, "application/json"));
                using var assignedRoster = await teacherClient.GetAsync(
                    $"/api/my-academic/teacher/sections/{assignedSection.Id}/roster");
                using var assignedEvaluations = await teacherClient.GetAsync(
                    $"/api/my-academic/teacher/sections/{assignedSection.Id}/evaluations");
                using var assignedAttendance = await teacherClient.PostAsync(
                    $"/api/my-academic/teacher/sections/{assignedSection.Id}/attendance",
                    new StringContent(JsonSerializer.Serialize(new { enrollmentId = assignedEnrollment.Id, date = today.ToString("yyyy-MM-dd"), status = 0 }), Encoding.UTF8, "application/json"));
                using var assignedGrade = await teacherClient.PostAsync(
                    $"/api/my-academic/teacher/sections/{assignedSection.Id}/grades",
                    new StringContent(JsonSerializer.Serialize(new { evaluationId = evaluation.Id, enrollmentId = assignedEnrollment.Id, score = 87.5m, comments = "Test" }), Encoding.UTF8, "application/json"));
                Assert.Equal(HttpStatusCode.OK, sections.StatusCode);
                Assert.Equal(HttpStatusCode.OK, teacherSchedule.StatusCode);
                Assert.Equal(HttpStatusCode.NotFound, unassignedReport.StatusCode);
                Assert.Equal(HttpStatusCode.NotFound, unassignedAttendance.StatusCode);
                Assert.Equal(HttpStatusCode.NotFound, unassignedGrade.StatusCode);
                Assert.Equal(HttpStatusCode.OK, assignedRoster.StatusCode);
                Assert.Equal(HttpStatusCode.OK, assignedEvaluations.StatusCode);
                Assert.Equal(HttpStatusCode.Created, assignedAttendance.StatusCode);
                Assert.Equal(HttpStatusCode.Created, assignedGrade.StatusCode);
                using var roster = JsonDocument.Parse(await assignedRoster.Content.ReadAsStringAsync());
                Assert.Single(roster.RootElement.EnumerateArray());
                Assert.Equal(assignedEnrollment.Id.ToString(), roster.RootElement[0].GetProperty("enrollmentId").GetString());
            }
        }
        finally
        {
            var assignment = await db.UserInstitutionRoles.SingleAsync(item =>
                item.UserId == "integration-test-user" && item.InstitutionId == InstitutionId);
            db.UserInstitutionRoles.Remove(assignment);
            db.UserInstitutionRoles.Add(new UserInstitutionRole(
                "integration-test-user", InstitutionId, operatorRole.Id));
            db.Entry(membership).Property(nameof(UserInstitution.Role)).CurrentValue = "TestOperator";
            db.Entry(membership).Property(nameof(UserInstitution.AccountType)).CurrentValue = "Staff";
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    public async Task SelfServiceEndpoints_RequireAuthentication()
    {
        using var client = _factory.CreateAnonymousClient();

        using var sections = await client.GetAsync("/api/my-academic/student/sections");
        using var guardianStudents = await client.GetAsync("/api/my-academic/guardian/students");
        using var teacherSections = await client.GetAsync("/api/my-academic/teacher/sections");
        using var studentFinance = await client.GetAsync("/api/my-finance/student/statement");
        using var guardianFinance = await client.GetAsync($"/api/my-finance/guardian/students/{Guid.NewGuid()}/statement");

        Assert.Equal(HttpStatusCode.Unauthorized, sections.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, guardianStudents.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, teacherSections.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, studentFinance.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, guardianFinance.StatusCode);
    }
}
