namespace EduNation.Domain.Entities
{
    public class Attendance
    {
        public Guid Id { get; private set; }
        public Guid EnrollmentId { get; private set; }
        public Guid? AttendanceSessionId { get; private set; }
        public DateOnly Date { get; private set; }
        public AttendanceStatus Status { get; private set; }
        public DateTimeOffset CreatedAt { get; private set; }
        public Guid InstitutionId { get; private set; }

        public Attendance(Guid enrollmentId, DateOnly date, AttendanceStatus status, Guid? attendanceSessionId = null)
        {
            if (enrollmentId == Guid.Empty)
                throw new ArgumentException("Enrollment id cannot be empty.", nameof(enrollmentId));

            if (date == DateOnly.MinValue)
                throw new ArgumentException("Attendance date cannot be empty.", nameof(date));

            ValidateStatus(status);

            Id = Guid.NewGuid();
            EnrollmentId = enrollmentId;
            if (attendanceSessionId == Guid.Empty) throw new ArgumentException("Attendance session id cannot be empty.", nameof(attendanceSessionId));
            AttendanceSessionId = attendanceSessionId;
            Date = date;
            Status = status;
            CreatedAt = DateTimeOffset.UtcNow;
        }

        public void UpdateStatus(AttendanceStatus status)
        {
            ValidateStatus(status);
            Status = status;
        }

        private static void ValidateStatus(AttendanceStatus status)
        {
            if (!Enum.IsDefined(status))
                throw new ArgumentOutOfRangeException(nameof(status), "Attendance status is invalid.");
        }

        private Attendance()
        {
        }
    }
}
