using EduNation.Application.Abstractions.Persistence;
using EduNation.Application.Exceptions;
using EduNation.Domain.Entities;

namespace EduNation.Application.Attendances
{
    public class CreateAttendanceUseCase
    {
        private readonly IAttendanceRepository _attendanceRepository;
        private readonly IEnrollmentRepository _enrollmentRepository;
        private readonly IAttendanceSessionRepository _attendanceSessionRepository;

        public CreateAttendanceUseCase(IAttendanceRepository attendanceRepository, IEnrollmentRepository enrollmentRepository, IAttendanceSessionRepository attendanceSessionRepository)
        {
            _attendanceRepository = attendanceRepository;
            _enrollmentRepository = enrollmentRepository;
            _attendanceSessionRepository = attendanceSessionRepository;
        }

        public async Task<AttendanceResponse> ExecuteAsync(AttendanceRequest request, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(request);

            var enrollment = await _enrollmentRepository.GetByIdAsync(request.EnrollmentId, cancellationToken);
            if (enrollment is null || enrollment.Status != EnrollmentStatus.Active)
                throw new NotFoundException("Enrollment not found or inactive.");

            if (request.AttendanceSessionId.HasValue)
            {
                var session = await _attendanceSessionRepository.GetByIdAsync(request.AttendanceSessionId.Value, cancellationToken);
                if (session is null)
                    throw new NotFoundException("Attendance session not found.");
                if (session.CourseSectionId != enrollment.CourseSectionId)
                    throw new ConflictException("Attendance session does not belong to the enrollment course section.");
                if (session.SessionDate != request.Date)
                    throw new ConflictException("Attendance date must match the attendance session date.");
            }
            var attendance = new Attendance(request.EnrollmentId, request.Date, request.Status, request.AttendanceSessionId);
            await _attendanceRepository.AddAsync(attendance, cancellationToken);

            return ToResponse(attendance);
        }

        internal static AttendanceResponse ToResponse(Attendance attendance)
        {
            return new AttendanceResponse
            {
                Id = attendance.Id,
                EnrollmentId = attendance.EnrollmentId,
                AttendanceSessionId = attendance.AttendanceSessionId,
                Date = attendance.Date,
                Status = attendance.Status,
                CreatedAt = attendance.CreatedAt
            };
        }
    }
}
