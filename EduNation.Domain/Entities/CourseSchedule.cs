namespace EduNation.Domain.Entities;

public sealed class CourseSchedule
{
    public Guid Id { get; private set; }
    public Guid InstitutionId { get; private set; }
    public Guid CourseSectionId { get; private set; }
    public DayOfWeek DayOfWeek { get; private set; }
    public TimeOnly StartTime { get; private set; }
    public TimeOnly EndTime { get; private set; }
    public Guid? CampusId { get; private set; }
    public string? Location { get; private set; }
    public ScheduleDeliveryMode DeliveryMode { get; private set; }
    public bool IsActive { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    private CourseSchedule() { }

    public CourseSchedule(
        Guid courseSectionId,
        DayOfWeek dayOfWeek,
        TimeOnly startTime,
        TimeOnly endTime,
        Guid? campusId,
        string? location,
        ScheduleDeliveryMode deliveryMode)
    {
        Id = Guid.NewGuid();
        CreatedAt = DateTimeOffset.UtcNow;
        IsActive = true;
        Update(courseSectionId, dayOfWeek, startTime, endTime, campusId, location, deliveryMode);
    }

    public void Update(
        Guid courseSectionId,
        DayOfWeek dayOfWeek,
        TimeOnly startTime,
        TimeOnly endTime,
        Guid? campusId,
        string? location,
        ScheduleDeliveryMode deliveryMode)
    {
        if (courseSectionId == Guid.Empty)
            throw new ArgumentException("Course section id is required.", nameof(courseSectionId));
        if (!Enum.IsDefined(dayOfWeek))
            throw new ArgumentOutOfRangeException(nameof(dayOfWeek));
        if (startTime >= endTime)
            throw new ArgumentException("Schedule start time must be before its end time.", nameof(startTime));
        if (campusId == Guid.Empty)
            throw new ArgumentException("Campus id cannot be empty.", nameof(campusId));
        if (!Enum.IsDefined(deliveryMode))
            throw new ArgumentOutOfRangeException(nameof(deliveryMode));

        var normalizedLocation = string.IsNullOrWhiteSpace(location) ? null : location.Trim();
        if (normalizedLocation?.Length > 120)
            throw new ArgumentException("Schedule location cannot exceed 120 characters.", nameof(location));
        if (deliveryMode is ScheduleDeliveryMode.OnSite or ScheduleDeliveryMode.Hybrid
            && campusId is null && normalizedLocation is null)
            throw new ArgumentException("An on-site or hybrid schedule requires a campus or location.", nameof(location));

        CourseSectionId = courseSectionId;
        DayOfWeek = dayOfWeek;
        StartTime = startTime;
        EndTime = endTime;
        CampusId = campusId;
        Location = normalizedLocation;
        DeliveryMode = deliveryMode;
    }

    public void Deactivate() => IsActive = false;
}
