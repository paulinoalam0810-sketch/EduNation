using EduNation.Application.Abstractions.Tenancy;
using EduNation.Application.Exceptions;
using EduNation.Domain.Entities;
using EduNation.Infrastructure.Persistence;
using EduNation.Infrastructure.Persistence.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace EduNation.Application.Tests.IntegrationTests;

public sealed class CourseScheduleRepositoryTests
{
    [Fact]
    public async Task AddAsync_ShouldRejectTeacherAndRoomConflictsButAllowNonOverlappingTimes()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(connection).Options;
        var institutionId = Guid.NewGuid();

        await using var db = new ApplicationDbContext(options, new DefaultTenantContext(institutionId, false));
        await db.Database.EnsureCreatedAsync();
        db.Institutions.Add(new Institution(institutionId, "Schedule test", "SCHEDULE-TEST"));
        await db.SaveChangesAsync();

        var teacherA = new Teacher("Ana", "Lopez", "teacher-a@schedule.test");
        var teacherB = new Teacher("Luis", "Perez", "teacher-b@schedule.test");
        var course = new Course("MATH", "Matemáticas", null, 4);
        var period = new AcademicPeriod("2026-2027", "2026-2027",
            new DateOnly(2026, 9, 1), new DateOnly(2027, 6, 30));
        var catalogItem = new SubjectCatalogItem("MATH", "Matemáticas");
        var institutionSubject = new InstitutionSubject(catalogItem.Id, "Matemáticas");
        var campus = new Campus("MAIN", "Campus principal");
        var sectionA = new CourseSection(course.Id, period.Id, teacherA.Id, "A", null, 30);
        var sectionB = new CourseSection(course.Id, period.Id, teacherB.Id, "B", null, 30);
        var sectionC = new CourseSection(course.Id, period.Id, teacherA.Id, "C", null, 30);
        sectionA.AssignInstitutionSubject(institutionSubject.Id);
        sectionB.AssignInstitutionSubject(institutionSubject.Id);
        sectionC.AssignInstitutionSubject(institutionSubject.Id);

        db.AddRange(teacherA, teacherB, course, period, catalogItem, institutionSubject, campus,
            sectionA, sectionB, sectionC);
        await db.SaveChangesAsync();

        var repository = new CourseScheduleRepository(db);
        var first = new CourseSchedule(sectionA.Id, DayOfWeek.Monday, new TimeOnly(8, 0), new TimeOnly(9, 0),
            campus.Id, "Aula 101", ScheduleDeliveryMode.OnSite);
        await repository.AddAsync(first, CancellationToken.None);

        var teacherConflict = new CourseSchedule(sectionC.Id, DayOfWeek.Monday, new TimeOnly(8, 30), new TimeOnly(9, 30),
            campus.Id, "Aula 102", ScheduleDeliveryMode.OnSite);
        await Assert.ThrowsAsync<ConflictException>(() => repository.AddAsync(teacherConflict, CancellationToken.None));

        var roomConflict = new CourseSchedule(sectionB.Id, DayOfWeek.Monday, new TimeOnly(8, 30), new TimeOnly(9, 30),
            campus.Id, "Aula 101", ScheduleDeliveryMode.OnSite);
        await Assert.ThrowsAsync<ConflictException>(() => repository.AddAsync(roomConflict, CancellationToken.None));

        var adjacent = new CourseSchedule(sectionB.Id, DayOfWeek.Monday, new TimeOnly(9, 0), new TimeOnly(10, 0),
            campus.Id, "Aula 101", ScheduleDeliveryMode.OnSite);
        await repository.AddAsync(adjacent, CancellationToken.None);

        Assert.Equal(2, await db.CourseSchedules.CountAsync());
    }
}
