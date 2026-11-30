using EduNation.Domain.Entities;

namespace EduNation.Application.Tests;

public sealed class CourseScheduleEntityTests
{
    [Fact]
    public void Constructor_ShouldNormalizeLocationAndSetDefaults()
    {
        var schedule = new CourseSchedule(
            Guid.NewGuid(), DayOfWeek.Monday, new TimeOnly(8, 0), new TimeOnly(9, 30),
            Guid.NewGuid(), "  Aula 204  ", ScheduleDeliveryMode.OnSite);

        Assert.NotEqual(Guid.Empty, schedule.Id);
        Assert.Equal(DayOfWeek.Monday, schedule.DayOfWeek);
        Assert.Equal(new TimeOnly(8, 0), schedule.StartTime);
        Assert.Equal(new TimeOnly(9, 30), schedule.EndTime);
        Assert.Equal("Aula 204", schedule.Location);
        Assert.Equal(ScheduleDeliveryMode.OnSite, schedule.DeliveryMode);
        Assert.True(schedule.IsActive);
    }

    [Fact]
    public void Constructor_ShouldAllowOnlineScheduleWithoutPhysicalLocation()
    {
        var schedule = new CourseSchedule(
            Guid.NewGuid(), DayOfWeek.Wednesday, new TimeOnly(10, 0), new TimeOnly(11, 0),
            null, null, ScheduleDeliveryMode.Online);

        Assert.Null(schedule.CampusId);
        Assert.Null(schedule.Location);
    }

    [Fact]
    public void Constructor_ShouldRejectEndTimeBeforeOrEqualToStartTime()
    {
        Assert.Throws<ArgumentException>(() => new CourseSchedule(
            Guid.NewGuid(), DayOfWeek.Monday, new TimeOnly(9, 0), new TimeOnly(9, 0),
            null, "Aula 1", ScheduleDeliveryMode.OnSite));
    }

    [Fact]
    public void Constructor_ShouldRequireLocationForOnSiteOrHybridDelivery()
    {
        Assert.Throws<ArgumentException>(() => new CourseSchedule(
            Guid.NewGuid(), DayOfWeek.Monday, new TimeOnly(8, 0), new TimeOnly(9, 0),
            null, null, ScheduleDeliveryMode.OnSite));
        Assert.Throws<ArgumentException>(() => new CourseSchedule(
            Guid.NewGuid(), DayOfWeek.Monday, new TimeOnly(8, 0), new TimeOnly(9, 0),
            null, null, ScheduleDeliveryMode.Hybrid));
    }

    [Fact]
    public void Update_ShouldReplaceScheduleAndDeactivate()
    {
        var schedule = new CourseSchedule(
            Guid.NewGuid(), DayOfWeek.Monday, new TimeOnly(8, 0), new TimeOnly(9, 0),
            null, "Aula 1", ScheduleDeliveryMode.OnSite);
        var newSectionId = Guid.NewGuid();

        schedule.Update(newSectionId, DayOfWeek.Friday, new TimeOnly(13, 0), new TimeOnly(14, 30),
            null, null, ScheduleDeliveryMode.Online);
        schedule.Deactivate();

        Assert.Equal(newSectionId, schedule.CourseSectionId);
        Assert.Equal(DayOfWeek.Friday, schedule.DayOfWeek);
        Assert.Equal(ScheduleDeliveryMode.Online, schedule.DeliveryMode);
        Assert.False(schedule.IsActive);
    }
}
