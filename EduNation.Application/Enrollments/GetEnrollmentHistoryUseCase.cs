using EduNation.Application.Abstractions.Persistence;
using EduNation.Application.Exceptions;
using EduNation.Domain.Entities;
namespace EduNation.Application.Enrollments;
public sealed class GetEnrollmentHistoryUseCase
{
    private readonly IEnrollmentRepository _repository;
    public GetEnrollmentHistoryUseCase(IEnrollmentRepository repository)=>_repository=repository;
    public async Task<IReadOnlyList<EnrollmentHistory>> ExecuteAsync(Guid enrollmentId,CancellationToken cancellationToken)
    {
        if(await _repository.GetByIdAsync(enrollmentId,cancellationToken) is null)
            throw new NotFoundException("Enrollment not found.");
        return await _repository.GetHistoryByEnrollmentIdAsync(enrollmentId,cancellationToken);
    }
}
