namespace EduNation.Application.Attendances;
public sealed class AttendanceSessionRequest
{
    public Guid CourseSectionId { get; set; }
    public DateOnly SessionDate { get; set; }
    public TimeOnly StartTime { get; set; }
    public string? Topic { get; set; }
}
public sealed class AttendanceSessionResponse
{
    public Guid Id { get; set; }
    public Guid CourseSectionId { get; set; }
    public DateOnly SessionDate { get; set; }
    public TimeOnly StartTime { get; set; }
    public string? Topic { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
